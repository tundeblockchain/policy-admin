namespace PolicyAdmin.Service.Rates;

internal enum RateFileFormat { Csv, Xlsx }

public sealed record RateLife(int Age, bool Smoker);

public sealed record RateKey(RateLife FirstLife, RateLife? SecondLife, int TermYears,
    string BenefitCode, string CoverBand);

internal sealed record RateVersion(Guid ProductVersionId, Guid RateVersionId, DateOnly EffectiveFrom,
    DateOnly? EffectiveTo)
{
    public bool CoversStartDate(DateOnly proposedStartDate) =>
        EffectiveFrom <= proposedStartDate && (EffectiveTo is null || proposedStartDate < EffectiveTo);
}

// The configured grid comes from the selected product, never from the uploaded rows.
internal sealed record RateGrid(Guid ProductVersionId, IReadOnlySet<RateKey> RequiredRates,
    IReadOnlySet<Guid> ExistingRateVersions, int RatePrecision, bool AllowZeroRates);

public sealed record RateError(string Code, long? Row = null, RateKey? Key = null);

internal sealed record RatePreview(RateVersion Version, IReadOnlyDictionary<RateKey, decimal> AnnualRates,
    IReadOnlyList<RateError> Errors);

public sealed record RateUpload(Stream Content, string Extension, Guid ProductVersionId,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo);

public sealed record RateImportResult(Guid? RateVersionId, int RowCount, IReadOnlyList<RateError> Errors);
