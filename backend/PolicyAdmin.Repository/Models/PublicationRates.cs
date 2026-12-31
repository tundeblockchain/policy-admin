namespace PolicyAdmin.Repository.Models;

public sealed record PublicationRate(int FirstAge, bool FirstSmoker, int? SecondAge, bool? SecondSmoker,
    int TermYears, string BenefitCode, string CoverBand, decimal AnnualRate, decimal? PreviousRate)
{
    private PublicationRate() : this(default, default, null, null, default, null!, null!, default, null) { }
}

public sealed record PublicationRateFilter(int? Age = null, bool? Smoker = null, int? TermYears = null,
    string? BenefitCode = null, string? CoverBand = null);

public sealed record PublicationRateQuery(Guid RateVersionId, Guid? PreviousRateVersionId,
    PublicationRateFilter Filter, int Skip, int Take);

public sealed record PublicationRateRows(long Total, PublicationRate[] Rows);
