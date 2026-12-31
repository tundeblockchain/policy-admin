using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Products;

namespace PolicyAdmin.Service.Simulations;

internal static class SimulationValidation
{
    public static bool IsValidBatch(SimulationBatch batch) =>
        batch.BatchId != Guid.Empty && batch.ProductVersionId != Guid.Empty &&
        batch.Scenarios is { Count: > 0 } &&
        batch.Scenarios.All(s => s is not null && s.ScenarioId != Guid.Empty) &&
        batch.Scenarios.Select(s => s.ScenarioId).Distinct().Count() == batch.Scenarios.Count;

    public static bool IsValidBasis(SimulationBasis basis, Guid productId)
    {
        if (basis?.Formula is not { } formula || basis.Rates is not { } rates ||
            formula.ProductVersionId != productId || rates.ProductVersionId != productId ||
            formula.FormulaVersionId == Guid.Empty || rates.RateVersionId == Guid.Empty ||
            rates.AnnualRates is null)
            return false;

        return IsValidFormula(formula);
    }

    public static bool IsValidFormula(PremiumFormula formula)
    {
        if (formula.Benefits is not { Count: > 0 } ||
            formula.Rounding is not (MidpointRounding.AwayFromZero or MidpointRounding.ToEven) ||
            !ValidCharges(formula.AnnualFeeGbp, formula.MinimumAnnualGbp))
            return false;

        HashSet<BenefitCode> codes = [];
        foreach (var benefit in formula.Benefits)
            if (benefit is null || !Enum.IsDefined(benefit.BenefitCode) || !codes.Add(benefit.BenefitCode) ||
                benefit.RateMultiplier <= 0 || benefit.MedicalLoadingPercent < 0 ||
                benefit.OccupationalLoadingPercent < 0 ||
                !ValidCharges(benefit.AnnualFeeGbp, benefit.MinimumAnnualGbp))
                return false;

        return true;
    }

    private static bool ValidCharges(decimal fee, decimal minimum) =>
        GbpPrecision.IsRepresentable(fee) && GbpPrecision.IsRepresentable(minimum);

    public static bool IsValidScenario(PremiumScenario scenario)
    {
        if (scenario.ProposedStartDate == default || scenario.FirstLife is not { Age: >= 0 } ||
            scenario.SecondLife?.Age < 0 || scenario.TermYears <= 0 || !Enum.IsDefined(scenario.Frequency) ||
            scenario.Benefits is not { Count: > 0 })
            return false;

        HashSet<BenefitCode> codes = [];
        foreach (var benefit in scenario.Benefits)
            if (benefit is null || !Enum.IsDefined(benefit.BenefitCode) || !codes.Add(benefit.BenefitCode) ||
                string.IsNullOrWhiteSpace(benefit.CoverBand) || benefit.CoverGbp <= 0 ||
                !GbpPrecision.IsRepresentable(benefit.CoverGbp))
                return false;

        return codes.Contains(BenefitCode.Life) && !(codes.Contains(BenefitCode.CriticalIllnessAccelerated) &&
            codes.Contains(BenefitCode.CriticalIllnessAdditional));
    }
}
