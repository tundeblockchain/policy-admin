using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Products;

public sealed record ProductCatalog(ProductDraft Defaults, IReadOnlyList<ProductVersion> Versions);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ProductDraft(
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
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
    string[] CoverBands)
{
    public decimal[] BandUpperLimitsGbp { get; init; } = [];

    private const int DefaultRatePrecision = 8;
    // System.Decimal stores at most 28 fractional decimal places.
    private const int DecimalScaleLimit = 28;

    public static ProductDraft CreateDefaults()
    {
        var defaults = LevelTermConfiguration.DemoDefaults;
        return new(null, null, defaults.MinimumEntryAge, defaults.MaximumEntryAge, defaults.MaximumExpiryAge,
            defaults.MinimumTermYears, defaults.MaximumTermYears, defaults.MinimumCoverGbp, defaults.MaximumCoverGbp,
            defaults.AllowSingle, defaults.AllowJointFirstDeath, defaults.AllowAccelerated, defaults.AllowAdditional,
            null, null, DefaultRatePrecision, false, []);
    }

    internal bool IsValid()
    {
        if (EffectiveFrom is null || EffectiveFrom == DateOnly.MinValue || EffectiveTo <= EffectiveFrom ||
            EffectiveFrom == DateOnly.MaxValue || EffectiveTo == DateOnly.MaxValue ||
            RatePrecision is < 0 or > DecimalScaleLimit || CoverBands is not { Length: > 0 } ||
            CoverBands.Any(code => string.IsNullOrWhiteSpace(code) || code != code.Trim() || code.Contains('\0')) ||
            CoverBands.Distinct(StringComparer.Ordinal).Count() != CoverBands.Length ||
            !CoverBandSelection.ValidLimits(CoverBands, BandUpperLimitsGbp))
            return false;

        var config = new LevelTermConfiguration(MinimumEntryAge, MaximumEntryAge, MaximumExpiryAge,
            MinimumTermYears, MaximumTermYears, MinimumCoverGbp, MaximumCoverGbp, AllowSingle, AllowJointFirstDeath,
            AllowAccelerated, AllowAdditional, MinimumCriticalIllnessGbp, MaximumCriticalIllnessGbp);
        return config.IsValid() && (!(AllowAccelerated || AllowAdditional) || MinimumCriticalIllnessGbp != null);
    }

    internal ProductVersion CreateVersion(string username) =>
        new(Guid.NewGuid(), EffectiveFrom!.Value, EffectiveTo, "Draft", MinimumEntryAge, MaximumEntryAge,
            MaximumExpiryAge, MinimumTermYears, MaximumTermYears, MinimumCoverGbp, MaximumCoverGbp, AllowSingle,
            AllowJointFirstDeath, AllowAccelerated, AllowAdditional, MinimumCriticalIllnessGbp, MaximumCriticalIllnessGbp,
            RatePrecision, AllowZeroRates, CoverBands, username, DateTime.UnixEpoch)
        {
            BandUpperLimitsGbp = BandUpperLimitsGbp
        };
}
