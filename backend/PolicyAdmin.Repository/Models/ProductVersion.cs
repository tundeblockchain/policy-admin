namespace PolicyAdmin.Repository.Models;

public sealed record ProductVersion(
    Guid ProductVersionId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string Status,
    int MinimumEntryAge,
    int MaximumEntryAge,
    int MaximumExpiryAge,
    int MinimumTermYears,
    int MaximumTermYears,
    decimal MinimumCoverGbp,
    decimal MaximumCoverGbp,
    bool AllowSingle,
    bool AllowJointFirstDeath,
    bool AllowAccelerated,
    bool AllowAdditional,
    decimal? MinimumCriticalIllnessGbp,
    decimal? MaximumCriticalIllnessGbp,
    int RatePrecision,
    bool AllowZeroRates,
    string[] CoverBands,
    string ChangedBy,
    DateTime DateModified)
{
    public decimal[] BandUpperLimitsGbp { get; init; } = [];

    private ProductVersion() : this(default, default, null, null!, default, default, default, default, default,
        default, default, false, false, false, false, null, null, default, false, [], null!, default) { }
}
