using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Underwriting;
using Xunit;
using static PolicyAdmin.Service.Policies.ApprovalTransaction;
using static PolicyAdmin.Service.Underwriting.AssessmentOutcome;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed class UnderwritingAccessTests
{
    private const decimal Limit = 500_000m;
    private static readonly UnderwritingAccess Maker = new("maker", "Test Maker", true, false,
        new AuthorityActor("maker", true, new HashSet<ApprovalTransaction> { UnderwritingDecision },
            new HashSet<ApprovalTransaction> { UnderwritingOverride }, Limit, null), Limit);

    private static UnderwritingLife Assessed(AssessmentOutcome outcome) =>
        new((int)LifePosition.First, (int)outcome, true, null);

    [Fact]
    public void ReferralWithinAuthorityCanProceedButHigherExposureNeedsApproval()
    {
        var referral = Assessed(Referred);
        Assert.True(Maker.CanPropose);
        Assert.False(Maker.RequiresApproval(referral, (int)Standard, false));
        Assert.False(Maker.RequiresApproval(Assessed(EvidenceRequired), (int)Rated, false));
        var senior = Maker with { Exposure = Limit + 1m };
        Assert.True(senior.RequiresApproval(referral, (int)Standard, false));
        Assert.False(senior.MayApprove("another"));
    }

    [Fact]
    public void InitialRatingAndChangesToExistingTermsHaveDifferentApprovalRequirements()
    {
        var rated = Assessed(Rated);
        Assert.False(Maker.RequiresApproval(rated, (int)Rated, false));
        Assert.True(Maker.RequiresApproval(rated, (int)Rated, true));
        Assert.True(Maker.RequiresApproval(rated, (int)Standard, false));
        Assert.True(Maker.RequiresApproval(Assessed(Declined), (int)Rated, false));
        Assert.True(Maker.RequiresApproval(Assessed(Standard), (int)Declined, false));
        Assert.False(Maker.RequiresApproval(Assessed(Declined), (int)Declined, false));
    }

    [Fact]
    public void CheckerMustBeIndependentAndWithinAuthority()
    {
        Assert.True(Maker.MayApprove("another"));
        Assert.False(Maker.MayApprove(null));
        Assert.False(Maker.MayApprove(Maker.Uid));
        var restricted = Maker with { Manage = false };
        Assert.False(restricted.CanPropose);
        Assert.False(restricted.MayApprove("another"));
        Assert.False((Maker with { Authority = null }).CanPropose);
    }

    [Fact]
    public void OfferDurationIsConfigurableAndMustBePositive()
    {
        new ApplicationSettings { OfferValidityDays = 1 }.Validate(DateTimeOffset.UnixEpoch);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ApplicationSettings { OfferValidityDays = 0 }.Validate(DateTimeOffset.UnixEpoch));
    }
}
