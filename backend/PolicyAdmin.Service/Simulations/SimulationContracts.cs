using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Rates;

namespace PolicyAdmin.Service.Simulations;

internal enum PaymentFrequency { Annual, Monthly }

internal enum SimulationFailure
{
    InvalidBatch, InvalidFormula, InvalidScenario, MissingBenefitFormula, MissingRate,
    MissingJointRate, InvalidRate, AmountOutOfRange, NegativeLastInstalment
}

// Only these factors can be configured. No expressions or executable code enter the calculation.
internal sealed record BenefitFormula(BenefitCode BenefitCode, decimal RateMultiplier = 1m,
    decimal MedicalLoadingPercent = 0m, decimal OccupationalLoadingPercent = 0m,
    decimal AnnualFeeGbp = 0m, decimal MinimumAnnualGbp = 0m);

internal sealed record PremiumFormula(Guid ProductVersionId, Guid FormulaVersionId,
    IReadOnlyList<BenefitFormula> Benefits, decimal AnnualFeeGbp = 0m, decimal MinimumAnnualGbp = 0m,
    MidpointRounding Rounding = MidpointRounding.AwayFromZero);

internal sealed record SimulationRates(Guid ProductVersionId, Guid RateVersionId,
    IReadOnlyDictionary<RateKey, decimal> AnnualRates);

internal sealed record SimulationBasis(PremiumFormula Formula, SimulationRates Rates);

internal sealed record SimulatedBenefit(BenefitCode BenefitCode, string CoverBand, decimal CoverGbp);

// Ages are synthetic ages at last birthday on the proposed start date.
internal sealed record PremiumScenario(Guid ScenarioId, DateOnly ProposedStartDate, RateLife FirstLife,
    RateLife? SecondLife, int TermYears, PaymentFrequency Frequency, IReadOnlyList<SimulatedBenefit> Benefits)
{
    public RateKey CreateRateKey(SimulatedBenefit benefit)
    {
        var first = FirstLife;
        var second = SecondLife;
        if (second is not null && (first.Age, first.Smoker).CompareTo((second.Age, second.Smoker)) > 0)
            (first, second) = (second, first);

        return new(first, second, TermYears, benefit.BenefitCode.ToString(), benefit.CoverBand);
    }
}

internal sealed record SimulationBatch(Guid BatchId, Guid ProductVersionId, SimulationBasis Current,
    SimulationBasis Proposed, IReadOnlyList<PremiumScenario> Scenarios);

internal sealed record BenefitBreakdown(BenefitCode BenefitCode, decimal AnnualRate, decimal BaseGbp,
    decimal MedicalLoadingGbp, decimal OccupationalLoadingGbp, decimal FeeGbp,
    decimal MinimumAdjustmentGbp, decimal TotalGbp);

internal sealed record PremiumBreakdown(IReadOnlyList<BenefitBreakdown> Benefits, decimal PolicyFeeGbp,
    decimal PolicyMinimumAdjustmentGbp, decimal AnnualGbp, decimal RegularInstalmentGbp, decimal LastInstalmentGbp);

internal sealed record SimulationOutcome(Guid FormulaVersionId, Guid RateVersionId,
    SimulationFailure? Failure, PremiumBreakdown? Premium);

internal sealed record ScenarioComparison(Guid ScenarioId, SimulationOutcome Current, SimulationOutcome Proposed)
{
    public decimal? AnnualDifferenceGbp => Proposed.Premium?.AnnualGbp - Current.Premium?.AnnualGbp;
}

internal sealed record SimulationBatchResult(Guid BatchId, Guid ProductVersionId, SimulationFailure? Failure,
    IReadOnlyList<ScenarioComparison> Comparisons);
