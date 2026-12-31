using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Products;

public enum BenefitCode { Life, CriticalIllnessAccelerated, CriticalIllnessAdditional }

public enum CoverBasis { Single, JointFirstDeath }

public sealed record LevelTermConfiguration(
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
    decimal? MinimumCriticalIllnessGbp = null,
    decimal? MaximumCriticalIllnessGbp = null)
{
    public static LevelTermConfiguration DemoDefaults { get; } = new(
        MinimumEntryAge: 18, MaximumEntryAge: 65, MaximumExpiryAge: 85,
        MinimumTermYears: 5, MaximumTermYears: 50,
        MinimumCoverGbp: 10_000m, MaximumCoverGbp: 5_000_000m,
        AllowSingle: true, AllowJointFirstDeath: true,
        AllowAccelerated: true, AllowAdditional: true);

    public bool IsValid() =>
        MinimumEntryAge >= 0 && MaximumEntryAge >= MinimumEntryAge &&
        MinimumTermYears > 0 && MaximumTermYears >= MinimumTermYears &&
        MaximumExpiryAge - (long)MaximumEntryAge >= MinimumTermYears &&
        MaximumExpiryAge - (long)MinimumEntryAge >= MaximumTermYears &&
        MinimumCoverGbp > 0 && MaximumCoverGbp >= MinimumCoverGbp &&
        GbpPrecision.IsRepresentable(MinimumCoverGbp) && GbpPrecision.IsRepresentable(MaximumCoverGbp) &&
        (AllowSingle || AllowJointFirstDeath) &&
        ((MinimumCriticalIllnessGbp is null && MaximumCriticalIllnessGbp is null) ||
         (MinimumCriticalIllnessGbp is decimal min && MaximumCriticalIllnessGbp is decimal max &&
          min > 0 && min <= max && GbpPrecision.IsRepresentable(min) && GbpPrecision.IsRepresentable(max)));

    public static LevelTermConfiguration FromVersion(PolicyAdmin.Repository.Models.ProductVersion row) =>
        new(row.MinimumEntryAge, row.MaximumEntryAge, row.MaximumExpiryAge, row.MinimumTermYears,
            row.MaximumTermYears, row.MinimumCoverGbp, row.MaximumCoverGbp, row.AllowSingle, row.AllowJointFirstDeath,
            row.AllowAccelerated, row.AllowAdditional, row.MinimumCriticalIllnessGbp, row.MaximumCriticalIllnessGbp);
}

public sealed record LevelTermVersion(
    Guid ProductVersionId, DateOnly EffectiveFrom, DateOnly? EffectiveTo,
    bool IsPublished, LevelTermConfiguration Configuration);

public sealed record LevelTermRequest(
    DateOnly ProposedStartDate, CoverBasis Basis, DateOnly FirstBirthDate,
    DateOnly? SecondBirthDate, int TermYears, decimal LifeCoverGbp,
    BenefitCode? CriticalIllness = null, decimal? CriticalIllnessGbp = null);

public enum VersionUse { NewOrRecalculated, UnchangedValidQuote, IssuedPolicy }

public enum EligibilityFailure
{
    Configuration, Lives, FirstEntryAge, SecondEntryAge, FirstExpiryAge,
    SecondExpiryAge, Term, Precision, Cover, CriticalIllness
}

public sealed record LevelTermBenefits(CoverBasis Basis, BenefitCode? CriticalIllness)
{
    public BenefitCode MainBenefit => BenefitCode.Life;
    public bool IncludesTerminalIllnessWithinLife => true;
    public bool CriticalIllnessReducesLife => CriticalIllness == BenefitCode.CriticalIllnessAccelerated;
}
