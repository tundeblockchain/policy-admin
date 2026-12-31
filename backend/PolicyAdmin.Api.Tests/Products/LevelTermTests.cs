using PolicyAdmin.Service.Products;
using Xunit;

namespace PolicyAdmin.Api.Tests.Products;

public sealed class LevelTermTests
{
    private static readonly DateOnly Start = new(2030, 7, 1);
    private static readonly LevelTermConfiguration Defaults = LevelTermConfiguration.DemoDefaults;
    private static readonly LevelTermRequest Single = new(Start, CoverBasis.Single, Start.AddYears(-30), null, 10, 100_000m);
    private readonly LevelTermService service = new();

    [Theory]
    [InlineData(18, 5, 10000, null)]
    [InlineData(35, 50, 5000000, null)]
    [InlineData(65, 20, 100000, null)]
    [InlineData(65, 21, 100000, EligibilityFailure.FirstExpiryAge)]
    [InlineData(17, 10, 100000, EligibilityFailure.FirstEntryAge)]
    [InlineData(66, 10, 100000, EligibilityFailure.FirstEntryAge)]
    [InlineData(30, 4, 100000, EligibilityFailure.Term)]
    [InlineData(30, 51, 100000, EligibilityFailure.Term)]
    [InlineData(30, 10, 9999, EligibilityFailure.Cover)]
    [InlineData(30, 10, 5000001, EligibilityFailure.Cover)]
    public void ChecksProductLimits(int age, int term, int cover, EligibilityFailure? expected)
    {
        var request = Single with { FirstBirthDate = Start.AddYears(-age), TermYears = term, LifeCoverGbp = cover };
        Assert.Equal(expected, service.EvaluateEligibility(Defaults, request).Failure);
    }

    [Fact]
    public void ChecksPrecisionIndependentlyOfLimits()
    {
        Assert.Equal(EligibilityFailure.Precision,
            service.EvaluateEligibility(Defaults, Single with { LifeCoverGbp = 10000.001m }).Failure);
        Assert.Equal(EligibilityFailure.Cover,
            service.EvaluateEligibility(Defaults, Single with { LifeCoverGbp = 9999.99m }).Failure);
        Assert.Equal(EligibilityFailure.Cover,
            service.EvaluateEligibility(Defaults, Single with { LifeCoverGbp = 5000000.01m }).Failure);
    }

    [Fact]
    public void ChecksBothBirthdaysAtProposedStart()
    {
        var joint = Single with { Basis = CoverBasis.JointFirstDeath, SecondBirthDate = Start.AddYears(-18) };
        Assert.Null(service.EvaluateEligibility(Defaults, joint).Failure);
        Assert.Equal(EligibilityFailure.SecondEntryAge, service.EvaluateEligibility(Defaults,
            joint with { ProposedStartDate = Start.AddDays(-1) }).Failure);
        Assert.Equal(EligibilityFailure.SecondExpiryAge, service.EvaluateEligibility(Defaults,
            joint with { SecondBirthDate = Start.AddYears(-65), TermYears = 21 }).Failure);
        Assert.Equal(EligibilityFailure.FirstEntryAge, service.EvaluateEligibility(Defaults,
            joint with { FirstBirthDate = Start.AddYears(-17) }).Failure);
        Assert.Equal(EligibilityFailure.Lives, service.EvaluateEligibility(Defaults,
            joint with { SecondBirthDate = null }).Failure);
        Assert.Equal(EligibilityFailure.Lives, service.EvaluateEligibility(Defaults,
            joint with { Basis = CoverBasis.Single }).Failure);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(BenefitCode.CriticalIllnessAccelerated, true)]
    [InlineData(BenefitCode.CriticalIllnessAdditional, false)]
    public void IncludesTerminalIllnessAndOptionalCriticalIllness(BenefitCode? benefit, bool reducesLife)
    {
        var request = Single with { CriticalIllness = benefit, CriticalIllnessGbp = benefit == null ? null : 1000m };
        var config = Defaults with { MinimumCriticalIllnessGbp = 1000m, MaximumCriticalIllnessGbp = 5000m };
        var result = service.EvaluateEligibility(config, request).Benefits;
        Assert.NotNull(result);
        Assert.True(result.IncludesTerminalIllnessWithinLife);
        Assert.Equal(reducesLife, result.CriticalIllnessReducesLife);
        Assert.Equal(benefit, result.CriticalIllness);
    }

    [Fact]
    public void AppliesVersionSpecificConfiguration()
    {
        var restricted = Defaults with { AllowAdditional = false, MaximumCoverGbp = 90_000m };
        Assert.Equal(EligibilityFailure.Cover, service.EvaluateEligibility(restricted, Single).Failure);
        Assert.Equal(EligibilityFailure.CriticalIllness, service.EvaluateEligibility(restricted,
            Single with { LifeCoverGbp = 90_000m, CriticalIllness = BenefitCode.CriticalIllnessAdditional }).Failure);
        Assert.Equal(EligibilityFailure.Configuration, service.EvaluateEligibility(
            Defaults with { MaximumCoverGbp = 1m }, Single).Failure);
    }

    [Fact]
    public void SelectsExactlyOnePublishedVersionByStartDate()
    {
        var first = new LevelTermVersion(Guid.NewGuid(), Start.AddYears(-1), Start, true, Defaults);
        var second = new LevelTermVersion(Guid.NewGuid(), Start, null, true, Defaults);
        const VersionUse use = VersionUse.NewOrRecalculated;
        Assert.Same(first, service.SelectProductVersion([second, first], Start.AddDays(-1), use));
        Assert.Same(second, service.SelectProductVersion([first, second], Start, use, first));
        Assert.Null(service.SelectProductVersion([first, second with { IsPublished = false }], Start, use));
        Assert.Null(service.SelectProductVersion([first with { EffectiveTo = null }, second], Start, use));
    }

    [Theory]
    [InlineData(VersionUse.UnchangedValidQuote)]
    [InlineData(VersionUse.IssuedPolicy)]
    public void PreservesOriginalTermsWithoutFallingBackToCurrentVersion(VersionUse use)
    {
        var original = new LevelTermVersion(Guid.NewGuid(), Start.AddYears(-1), null, true, Defaults);
        var next = new LevelTermVersion(Guid.NewGuid(), Start, null, true,
            Defaults with { MaximumCoverGbp = 90_000m });
        Assert.Same(original, service.SelectProductVersion([next], Start, use, original));
        Assert.Null(service.SelectProductVersion([next], Start, use));
    }
}
