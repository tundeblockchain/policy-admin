using System.Buffers.Binary;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Rates;

namespace PolicyAdmin.Service.Simulations;

internal static class SimulationMapping
{
    private static bool TryCode<T>(string value, out T code) where T : struct, Enum =>
        Enum.TryParse(value, out code) && Enum.IsDefined(code) && code.ToString() == value;

    internal static PremiumFormula? ReadFormula(FormulaVersion row)
    {
        if (!TryCode<MidpointRounding>(row.Rounding, out var mode) || row.Benefits is not { Length: > 0 })
            return null;
        List<BenefitFormula> terms = [];
        foreach (var item in row.Benefits)
        {
            if (item is null || !TryCode<BenefitCode>(item.BenefitCode, out var code))
                return null;
            terms.Add(new(code, item.RateMultiplier, item.MedicalLoadingPercent, item.OccupationalLoadingPercent,
                item.AnnualFeeGbp, item.MinimumAnnualGbp));
        }
        var formula = new PremiumFormula(row.ProductVersionId, row.FormulaVersionId, terms, row.PolicyFeeGbp,
            row.MinimumAnnualGbp, mode);
        return SimulationValidation.IsValidFormula(formula) && terms.Any(t => t.BenefitCode == BenefitCode.Life)
            ? formula : null;
    }

    // PostgreSQL orders UUIDs by network bytes. Keep the random suffix unique across batches.
    private static Guid CreateScenarioId(int ordinal)
    {
        var bytes = Guid.NewGuid().ToByteArray(bigEndian: true);
        BinaryPrimitives.WriteInt32BigEndian(bytes, ordinal);
        return new Guid(bytes, bigEndian: true);
    }

    internal static PremiumScenario[]? ReadScenarios(ScenarioRequest[] inputs)
    {
        if (inputs is not { Length: > 0 })
            return null;

        List<PremiumScenario> scenarios = [];
        foreach (var input in inputs)
        {
            if (input is null || !TryCode<PaymentFrequency>(input.Frequency, out var frequency) ||
                input.SecondAge.HasValue != input.SecondSmoker.HasValue || input.Covers is not { Length: > 0 } ||
                input.ProposedStartDate == DateOnly.MaxValue)
                return null;

            List<SimulatedBenefit> benefits = [];
            foreach (var cover in input.Covers)
            {
                if (cover is null || !TryCode<BenefitCode>(cover.BenefitCode, out var code) ||
                    cover.CoverBand is null || cover.CoverBand.Contains('\0'))
                    return null;
                benefits.Add(new(code, cover.CoverBand, cover.CoverGbp));
            }

            RateLife? second = input.SecondAge is int age ? new(age, input.SecondSmoker!.Value) : null;
            var scenario = new PremiumScenario(CreateScenarioId(scenarios.Count), input.ProposedStartDate,
                new(input.FirstAge, input.FirstSmoker), second, input.TermYears, frequency, benefits);
            if (!SimulationValidation.IsValidScenario(scenario))
                return null;
            scenarios.Add(scenario);
        }
        return scenarios.ToArray();
    }

    internal static SimulationKey MapKey(RateKey key) =>
        new(key.FirstLife.Age, key.FirstLife.Smoker, key.SecondLife?.Age, key.SecondLife?.Smoker,
            key.TermYears, key.BenefitCode, key.CoverBand);

    internal static SimulationDetail BuildHistory(SimulationBatch batch, SimulationBatchResult result)
    {
        var header = new SimulationHeader(batch.BatchId, batch.ProductVersionId, batch.Current.Formula.FormulaVersionId,
            batch.Current.Rates.RateVersionId, batch.Proposed.Formula.FormulaVersionId,
            batch.Proposed.Rates.RateVersionId, string.Empty, DateTime.UnixEpoch);
        var scenarios = batch.Scenarios.Select(s => new ScenarioRow(s.ScenarioId, s.ProposedStartDate,
            s.FirstLife.Age, s.FirstLife.Smoker, s.SecondLife?.Age, s.SecondLife?.Smoker,
            s.TermYears, s.Frequency.ToString())).ToArray();
        var covers = batch.Scenarios.SelectMany(s => s.Benefits.Select(b =>
            new CoverRow(s.ScenarioId, b.BenefitCode.ToString(), b.CoverBand, b.CoverGbp))).ToArray();
        List<PremiumRow> outcomes = [];
        List<BreakdownRow> lines = [];
        foreach (var comparison in result.Comparisons)
        {
            AddOutcome(comparison.ScenarioId, false, comparison.Current);
            AddOutcome(comparison.ScenarioId, true, comparison.Proposed);
        }
        return new(header, scenarios, covers, outcomes.ToArray(), lines.ToArray());

        void AddOutcome(Guid id, bool proposed, SimulationOutcome outcome)
        {
            var premium = outcome.Premium;
            outcomes.Add(new(id, proposed, outcome.Failure?.ToString(), premium?.PolicyMinimumAdjustmentGbp,
                premium?.AnnualGbp, premium?.RegularInstalmentGbp, premium?.LastInstalmentGbp));
            if (premium is null)
                return;
            foreach (var line in premium.Benefits)
                lines.Add(new(id, proposed, line.BenefitCode.ToString(), line.AnnualRate, line.BaseGbp,
                    line.MedicalLoadingGbp, line.OccupationalLoadingGbp, line.FeeGbp,
                    line.MinimumAdjustmentGbp, line.TotalGbp));
        }
    }
}
