namespace PolicyAdmin.Repository.Models;

public sealed record RateVersionSummary(Guid RateVersionId, Guid ProductVersionId, DateOnly EffectiveFrom,
    DateOnly? EffectiveTo, string Status, int RowCount, string? CreatedBy = null);

public sealed record RateDraft(RateVersionSummary Version, RateEntry[] Entries);

public sealed record RateEntry(int FirstAge, bool FirstSmoker, int? SecondAge, bool? SecondSmoker,
    int TermYears, string BenefitCode, string CoverBand, decimal AnnualRate);
