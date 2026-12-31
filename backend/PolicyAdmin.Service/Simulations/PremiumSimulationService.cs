using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Simulations;

internal sealed class PremiumSimulationService : IPremiumSimulationService
{
    private const decimal RateUnitGbp = 1_000m;
    private const decimal PercentPerUnit = 100m;
    private const int MonthlyInstalments = 12;
    private const int GbpDecimalPlaces = 2;

    public SimulationBatchResult ComparePremiums(SimulationBatch batch, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!SimulationValidation.IsValidBatch(batch))
            return new(batch.BatchId, batch.ProductVersionId, SimulationFailure.InvalidBatch, []);
        if (!SimulationValidation.IsValidBasis(batch.Current, batch.ProductVersionId) ||
            !SimulationValidation.IsValidBasis(batch.Proposed, batch.ProductVersionId))
            return new(batch.BatchId, batch.ProductVersionId, SimulationFailure.InvalidFormula, []);

        List<ScenarioComparison> results = [];
        foreach (var scenario in batch.Scenarios)
        {
            token.ThrowIfCancellationRequested();
            var valid = SimulationValidation.IsValidScenario(scenario);
            results.Add(new(scenario.ScenarioId, EvaluateScenario(scenario, batch.Current, valid),
                EvaluateScenario(scenario, batch.Proposed, valid)));
        }
        return new(batch.BatchId, batch.ProductVersionId, null, results);
    }

    private static SimulationOutcome EvaluateScenario(PremiumScenario scenario, SimulationBasis basis, bool valid)
    {
        var formula = basis.Formula;
        var rates = basis.Rates;
        SimulationOutcome Block(SimulationFailure failure) =>
            new(formula.FormulaVersionId, rates.RateVersionId, failure, null);

        if (!valid)
            return Block(SimulationFailure.InvalidScenario);

        try
        {
            List<BenefitBreakdown> lines = [];
            foreach (var benefit in scenario.Benefits)
            {
                var terms = formula.Benefits.SingleOrDefault(b => b.BenefitCode == benefit.BenefitCode);
                if (terms is null)
                    return Block(SimulationFailure.MissingBenefitFormula);
                if (!rates.AnnualRates.TryGetValue(scenario.CreateRateKey(benefit), out var rate))
                    return Block(scenario.SecondLife is null
                        ? SimulationFailure.MissingRate : SimulationFailure.MissingJointRate);
                if (rate < 0)
                    return Block(SimulationFailure.InvalidRate);

                lines.Add(CalculateBenefit(terms, benefit.CoverGbp, rate));
            }

            var subtotal = lines.Sum(line => line.TotalGbp) + formula.AnnualFeeGbp;
            var adjusted = Math.Max(formula.MinimumAnnualGbp, subtotal);
            var annual = decimal.Round(adjusted, GbpDecimalPlaces, formula.Rounding);
            var count = scenario.Frequency == PaymentFrequency.Monthly ? MonthlyInstalments : 1;
            var regular = decimal.Round(adjusted / count, GbpDecimalPlaces, formula.Rounding);
            var last = annual - regular * (count - 1);
            if (last < 0)
                return Block(SimulationFailure.NegativeLastInstalment);
            if (!GbpPrecision.IsRepresentable(annual) || !GbpPrecision.IsRepresentable(regular) ||
                !GbpPrecision.IsRepresentable(last))
                return Block(SimulationFailure.AmountOutOfRange);

            return new(formula.FormulaVersionId, rates.RateVersionId, null,
                new(lines, formula.AnnualFeeGbp, adjusted - subtotal, annual, regular, last));
        }
        catch (OverflowException)
        {
            return Block(SimulationFailure.AmountOutOfRange);
        }
    }

    private static BenefitBreakdown CalculateBenefit(BenefitFormula terms, decimal coverGbp, decimal rate)
    {
        var premium = coverGbp / RateUnitGbp * rate * terms.RateMultiplier;
        // A positive rate can underflow before later loading factors would make the charge material.
        if (rate > 0 && premium == 0)
            throw new OverflowException("Base premium is below decimal precision.");

        var medical = premium * terms.MedicalLoadingPercent / PercentPerUnit;
        var occupational = premium * terms.OccupationalLoadingPercent / PercentPerUnit;
        var subtotal = premium + medical + occupational + terms.AnnualFeeGbp;
        var total = Math.Max(terms.MinimumAnnualGbp, subtotal);
        return new(terms.BenefitCode, rate, premium, medical, occupational, terms.AnnualFeeGbp,
            total - subtotal, total);
    }
}
