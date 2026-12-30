using PolicyAdmin.Service.Policies;
using Xunit;
using static PolicyAdmin.Service.Policies.ApprovalTransaction;
using static PolicyAdmin.Service.Policies.AuthorityOutcome;

namespace PolicyAdmin.Api.Tests.Authority;

public class AuthorityPolicyTests
{
    private readonly AuthorityPolicy policy = new();
    private static AuthorityActor Actor(string subject) =>
        new(subject, true, Enum.GetValues<ApprovalTransaction>().ToHashSet(),
            Enum.GetValues<ApprovalTransaction>().ToHashSet(), 500_000m, 100_000m);

    private readonly AuthorityActor maker = Actor("demo-maker");
    private readonly AuthorityActor checker = Actor("demo-checker");

    private static Dictionary<ApprovalTransaction, bool> Rule(ApprovalTransaction action, bool required) =>
        new() { [action] = required };

    [Theory]
    [InlineData(UnderwritingDecision, 499999, Permitted)]
    [InlineData(UnderwritingDecision, 500000, Permitted)]
    [InlineData(UnderwritingDecision, 500001, Escalate)]
    [InlineData(ClaimDecision, 100000, Permitted)]
    [InlineData(ClaimDecision, 100001, Escalate)]
    [InlineData(UnderwritingOverride, 500001, Escalate)]
    public void DecisionUsesSeparateInclusiveLimits(ApprovalTransaction action, int amount, AuthorityOutcome expected)
    {
        var request = new AuthorityRequest(action, maker.Subject, amount);
        Assert.Equal(expected, policy.Submit(request, maker, Rule(action, false)));
        Assert.Equal(expected, policy.Review(request, checker));
    }

    [Fact]
    public void PendingReviewNeedsAnotherAuthorisedPersonEvenWhenMakerHasBothGrants()
    {
        var request = new AuthorityRequest(RateChange, maker.Subject, null);
        var rules = Rule(RateChange, true);
        rules[ProductPublication] = false;
        Assert.Equal(AwaitingApproval, policy.Submit(request, maker, rules));
        Assert.Equal(Permitted, policy.Submit(request with { Transaction = ProductPublication }, maker, rules));
        Assert.Equal(Denied, policy.Review(request, maker));
        Assert.Equal(Denied, policy.Review(request, checker with { MayApprove = new HashSet<ApprovalTransaction>() }));
        Assert.Equal(Permitted, policy.Review(request, checker));
    }

    [Fact]
    public void MandatoryIndependentHumanPaymentCheckCannotBeDisabled()
    {
        var payment = new AuthorityRequest(ClaimPayment, maker.Subject, 500m);
        Assert.Equal(AwaitingApproval, policy.Submit(payment, maker, Rule(ClaimPayment, false)));
        Assert.Equal(AwaitingApproval, policy.Submit(payment, maker, Rule(ClaimDecision, false)));
        Assert.Equal(Denied, policy.Review(payment, maker));
        Assert.Equal(Denied, policy.Review(payment, checker with { IsHuman = false }));
        Assert.Equal(Denied, policy.Review(payment, checker with { ClaimsLimit = null }));
        Assert.Equal(Escalate, policy.Review(payment, checker with { ClaimsLimit = 499.99m }));
        Assert.Equal(Permitted, policy.Review(payment, checker with { ClaimsLimit = 500m }));
    }

    [Fact]
    public void MissingConfigurationOrInvalidRequestsFailClosed()
    {
        var request = new AuthorityRequest(UnderwritingDecision, maker.Subject, 500m);
        var rules = Rule(UnderwritingDecision, false);
        Assert.Equal(Denied, policy.Submit(request, maker, Rule(UnderwritingOverride, true)));
        Assert.Equal(Denied, policy.Submit(request, checker, rules));
        Assert.Equal(Denied, policy.Submit(request, maker with { MaySubmit = new HashSet<ApprovalTransaction>() }, rules));
        Assert.Equal(Denied, policy.Submit(request, maker with { UnderwritingLimit = null }, rules));
        Assert.Equal(Denied, policy.Review(request with { MakerSubject = " " }, checker));
        Assert.Equal(Denied, policy.Review(request, checker with { Subject = maker.Subject + " " }));
        Assert.Equal(Denied, policy.Review(request with { AssessedAmount = null }, checker));
        Assert.Equal(Denied, policy.Review(request with { AssessedAmount = -1 }, checker));
        Assert.Equal(Denied, policy.Review(request with { Transaction = (ApprovalTransaction)0 }, checker));
    }
}
