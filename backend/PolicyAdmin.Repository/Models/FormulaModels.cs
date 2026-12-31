using System.Text.Json.Serialization;

namespace PolicyAdmin.Repository.Models;

public sealed record FormulaTerm(string BenefitCode, decimal RateMultiplier, decimal MedicalLoadingPercent,
    decimal OccupationalLoadingPercent, decimal AnnualFeeGbp, decimal MinimumAnnualGbp)
{
    private FormulaTerm() : this(null!, default, default, default, default, default) { }
}

public sealed record FormulaVersion(Guid FormulaVersionId, Guid ProductVersionId, decimal PolicyFeeGbp, decimal MinimumAnnualGbp,
    string Rounding, FormulaTerm[] Benefits, string ChangedBy, DateTime DateModified)
{
    private FormulaVersion() : this(default, default, default, default, null!, [], null!, default) { }
}

public sealed record SimulationHeader(Guid BatchId, Guid ProductVersionId, Guid CurrentFormulaVersionId, Guid CurrentRateVersionId,
    Guid ProposedFormulaVersionId, Guid ProposedRateVersionId, string ChangedBy,
    DateTime DateModified)
{
    private SimulationHeader() : this(default, default, default, default, default, default, null!, default) { }
}

public sealed record ScenarioRow(Guid ScenarioId, DateOnly ProposedStartDate, int FirstAge, bool FirstSmoker, int? SecondAge,
    bool? SecondSmoker, int TermYears, string Frequency)
{
    private ScenarioRow() : this(default, default, default, default, default, default, default, null!) { }
}

public sealed record CoverRow(Guid ScenarioId, string BenefitCode, string CoverBand, decimal CoverGbp)
{
    private CoverRow() : this(default, null!, null!, default) { }
}

public sealed record PremiumRow(Guid ScenarioId, bool IsProposed, string? FailureCode, decimal? PolicyMinimumAdjustmentGbp,
    decimal? AnnualGbp, decimal? RegularInstalmentGbp, decimal? LastInstalmentGbp)
{
    private PremiumRow() : this(default, default, default, default, default, default, default) { }
}

public sealed record BreakdownRow(Guid ScenarioId, bool IsProposed, string BenefitCode,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)]
    decimal AnnualRate, decimal BaseGbp,
    decimal MedicalLoadingGbp, decimal OccupationalLoadingGbp, decimal FeeGbp,
    decimal MinimumAdjustmentGbp, decimal TotalGbp)
{
    private BreakdownRow() : this(default, default, null!, default, default, default, default, default, default, default) { }
}

public sealed record SimulationKey(int FirstAge, bool FirstSmoker, int? SecondAge, bool? SecondSmoker, int TermYears,
    string BenefitCode, string CoverBand)
{
    private SimulationKey() : this(default, default, default, default, default, null!, null!) { }
}

public sealed record SimulationRate(decimal? AnnualRate)
{
    private SimulationRate() : this((decimal?)null) { }
}

public sealed record SimulationDetail(SimulationHeader Batch, ScenarioRow[] Scenarios, CoverRow[] Covers,
    PremiumRow[] Results, BreakdownRow[] Benefits);
