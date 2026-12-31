using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;
using Xunit;
using static PolicyAdmin.Service.Services.ApprovalAction;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Api.Tests.Authority;

public sealed class ApprovalWorkflowTests
{
    private const string Maker = "maker", Checker = "checker";
    private const long Revision = 18;
    private static readonly ApprovalRow Pending = new(Guid.NewGuid(), "ClaimPayment", "Sample", 500m, "Pending",
        Maker, "maker@example.test", null, Revision, null, "maker@example.test", DateTime.UnixEpoch);
    private readonly DemoApprovals demo = new()
    {
        MaximumAmount = 2_000m,
        People = { [Maker] = new(500m, 500m), [Checker] = new(500m, 500m) }
    };

    private static ApprovalState Snapshot(ApprovalRow row, bool revoked = false)
    {
        ManagedUser Person(string id) => new(id, id + "@example.test", id, ["Review", "Make"], null, true, 1);
        ManagedRole review = new("Review", revoked ? [] : [DemoApprovals.Fetch, DemoApprovals.Approve], 1);
        ManagedRole make = new("Make", [DemoApprovals.Fetch, DemoApprovals.Submit], 1);
        return new(new([Person(Maker), Person(Checker)], [review, make]), [row]);
    }

    private ApprovalWorkflow Workflow => new(new AuthorityPolicy(), demo);

    [Theory]
    [InlineData(Approve, "Approved")]
    [InlineData(Reject, "Rejected")]
    [InlineData(Refer, "Referred")]
    public void IndependentReviewRechecksAuthorityAndPreservesRequest(ApprovalAction action, string status)
    {
        var change = new ApprovalChange(Revision, "  Check details  ");
        var state = Snapshot(Pending);
        Assert.Equal(Forbidden, Workflow.Change(state, Maker, action, change).Outcome);
        Assert.Equal(Forbidden, Workflow.Change(Snapshot(Pending, true), Checker, action, change).Outcome);
        Assert.Equal(Conflict, Workflow.Change(Snapshot(Pending with { Amount = 501m }), Checker, action, change).Outcome);
        Assert.Equal(Invalid, Workflow.Change(state, Checker, action, change with { Amount = 1m }).Outcome);
        var decision = Workflow.Change(state, Checker, action, change);
        Assert.Equal(Allowed, decision.Outcome);
        Assert.Equal(new ApprovalWrite(Pending.Id, Pending.Transaction, Pending.Description, Pending.Amount,
            status, Revision, Checker, "checker@example.test", "Check details", Checker, "checker@example.test"),
            decision.Write);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData(" \uFEFF ")]
    [InlineData("bad\0input")]
    public void RejectionRequiresAValidReason(string? reason) =>
        Assert.Equal(Invalid, Workflow.Change(Snapshot(Pending), Checker, Reject, new(Revision, reason)).Outcome);

    [Fact]
    public void ReasonsAreBoundedAndOptionalForWithdrawal()
    {
        var state = Snapshot(Pending);
        Assert.Equal(Invalid, Workflow.Change(state, Checker, Reject, new(Revision, new string('a', 501))).Outcome);
        Assert.Equal(Allowed, Workflow.Change(state, Checker, Reject, new(Revision, new string('a', 500))).Outcome);
        Assert.Equal(Forbidden, Workflow.Change(state, Checker, Withdraw, new(Revision)).Outcome);
        var result = Workflow.Change(state, Maker, Withdraw, new(Revision));
        Assert.Equal(Allowed, result.Outcome);
        Assert.Equal("Withdrawn", result.Write!.Status);
        Assert.Null(result.Write.CheckerName);
        Assert.Null(result.Write.CheckerUid);
    }

    [Fact]
    public void OnlyTheMakerCanResubmitAndTheOriginalDecisionIsStale()
    {
        var referred = Snapshot(Pending with { Status = "Referred", Checker = Checker, Reason = "Correct amount" });
        var change = new ApprovalChange(Revision, "Updated", "Corrected", 400m);
        Assert.Equal(Forbidden, Workflow.Change(referred, Checker, Resubmit, change).Outcome);
        Assert.Equal(Conflict, Workflow.Change(referred, Maker, Withdraw, new(Revision)).Outcome);
        Assert.Equal(Invalid, Workflow.Change(referred, Maker, Resubmit, change with { Amount = null }).Outcome);
        Assert.Equal(Invalid, Workflow.Change(referred, Maker, Resubmit, change with { Amount = 2_001m }).Outcome);
        Assert.Equal(Invalid, Workflow.Change(referred, Maker, Resubmit, change with { Amount = 10.001m }).Outcome);
        Assert.Equal(Invalid, Workflow.Change(referred, Maker, Resubmit, change with { Description = " " }).Outcome);
        Assert.Equal(Invalid, Workflow.Change(referred, Maker, Resubmit, change with { Description = "\uFEFF" }).Outcome);
        var result = Workflow.Change(referred, Maker, Resubmit, change);
        Assert.Equal(new ApprovalWrite(Pending.Id, Pending.Transaction, "Corrected", 400m, "Pending",
            Revision, Maker, "maker@example.test", "Updated"), result.Write);
        var updated = Snapshot(Pending with { Revision = Revision + 1 });
        Assert.Equal(Conflict, Workflow.Change(updated, Checker, Approve, new(Revision)).Outcome);
        Assert.Equal(Invalid, Workflow.Change(updated, Checker, Approve, new(0)).Outcome);
    }

    [Theory]
    [InlineData("Pending", true, true, false)]
    [InlineData("Referred", false, false, true)]
    [InlineData("Approved", false, false, false)]
    [InlineData("Rejected", false, false, false)]
    [InlineData("Withdrawn", false, false, false)]
    public void AvailableActionsReflectCurrentStateAndActor(string status, bool review, bool withdraw, bool resubmit)
    {
        var row = Pending with { Status = status };
        var state = Snapshot(row);
        var owner = Workflow.Describe(row, demo.Resolve(state.Access, Maker)!);
        var checker = Workflow.Describe(row, demo.Resolve(state.Access, Checker)!);
        Assert.False(owner.CanApprove || owner.CanReject || owner.CanRefer);
        Assert.Equal(withdraw, owner.CanWithdraw);
        Assert.Equal(resubmit, owner.CanResubmit);
        Assert.False(checker.CanWithdraw || checker.CanResubmit);
        Assert.Equal(review, checker.CanApprove);
        Assert.Equal(review, checker.CanReject);
        Assert.Equal(review, checker.CanRefer);
    }
}
