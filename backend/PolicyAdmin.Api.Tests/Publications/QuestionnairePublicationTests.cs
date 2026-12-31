using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Publications;
using PolicyAdmin.Service.Services;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class QuestionnairePublicationTests
{
    private const string Author = "staff@example.test", OtherAuthor = "ADMIN@example.test";
    private static readonly QuestionnaireRow Form = new(Product.ProductVersionId, Guid.NewGuid(),
        [new("abroad", 1, "Travel?", "YesNo", true, [], null, null, null)], Author, DateTime.UnixEpoch);
    private static readonly RuleVersionRow Rules = new(Form.QuestionnaireVersionId, Guid.NewGuid(),
        [new("travel", 1, "abroad", "Equal", "Yes", "Refer", "Check travel")], Author, DateTime.UnixEpoch);
    internal static readonly QuestionnaireSubmission Pair = new(Form.QuestionnaireVersionId, Rules.RuleVersionId);
    internal static readonly QuestionnairePublicationRow Request = new(Guid.NewGuid(), Pair.QuestionnaireVersionId,
        Pair.RuleVersionId, "Pending", Maker, Author, null, Revision, null, Author, DateTime.UnixEpoch);
    private readonly DemoApprovals demo = new()
    {
        People = { [Maker] = new(null, null), [Checker] = new(null, null) },
        RequiresApproval = { [ApprovalTransaction.ProductPublication] = true }
    };
    private QuestionnairePublicationWorkflow Workflow => new(new ApprovalWorkflow(new AuthorityPolicy(), demo));

    internal static QuestionnairePublicationState Snapshot(string status = "Pending", string[]? grants = null) =>
        new(State(grants).Access, [Request with { Status = status }], [Form], [Rules]);

    [Theory]
    [InlineData("Pending")]
    [InlineData("Referred")]
    [InlineData("Published")]
    public void RejectsDuplicateAttempts(string status)
    {
        var result = Workflow.Submit(Snapshot(status), Maker, Pair);
        Assert.Equal(AccessOutcome.Conflict, result.Outcome);
        Assert.Null(result.Write);
    }

    [Theory]
    [InlineData("Withdrawn")]
    [InlineData("Rejected")]
    public void CreatesFreshAttemptForSamePair(string status)
    {
        var result = Workflow.Submit(Snapshot(status), Maker, Pair);
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        var attempt = result.Write!.Attempt;
        Assert.NotEqual(Request.Id, attempt.Id);
        Assert.Null(attempt.Revision);
        Assert.Equal("Pending", attempt.Status);
        Assert.Equal(Maker, attempt.ActorUid);
    }

    [Fact]
    public void RejectsRuleBelongingToAnotherQuestionnaire()
    {
        var state = Snapshot() with { Rows = [], Rules = [Rules with { QuestionnaireVersionId = Guid.NewGuid() }] };
        Assert.Equal(AccessOutcome.Missing, Workflow.Submit(state, Maker, Pair).Outcome);
    }

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("refer")]
    public void DeniesBothAuthorsAndSubmitterReview(string operation)
    {
        var formCreator = Snapshot() with { Questionnaires = [Form with { ChangedBy = OtherAuthor }] };
        var rulesCreator = Snapshot() with { Rules = [Rules with { ChangedBy = OtherAuthor }] };
        foreach (var (state, uid) in new[] { (formCreator, Checker), (rulesCreator, Checker), (Snapshot(), Maker) })
        {
            var item = Workflow.Describe(state, Request, demo.Resolve(state.Access, uid)!);
            Assert.False(item.CanApprove || item.CanRefer || item.CanReject);
            var result = Workflow.Change(state, uid, Request.Id, operation, new(Revision, "Review"));
            Assert.Equal(AccessOutcome.Forbidden, result.Outcome);
            Assert.Null(result.Write);
        }
    }

    [Theory]
    [InlineData("Pending", Checker, "approve", "Published")]
    [InlineData("Pending", Checker, "reject", "Rejected")]
    [InlineData("Pending", Checker, "refer", "Referred")]
    [InlineData("Pending", Maker, "withdraw", "Withdrawn")]
    [InlineData("Referred", Maker, "withdraw", "Withdrawn")]
    [InlineData("Referred", Maker, "resubmit", "Pending")]
    public void PinsDecisionToImmutablePairAndRevision(string before, string actor, string action, string after)
    {
        var result = Workflow.Change(Snapshot(before), actor, Request.Id, action, new(Revision, "Reason"));
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        var write = result.Write!;
        Assert.Equal(Form.QuestionnaireVersionId, write.QuestionnaireVersionId);
        Assert.Equal(Rules.RuleVersionId, write.RuleVersionId);
        Assert.Equal(Revision, write.Attempt.Revision);
        Assert.Equal(Request.Id, write.Attempt.Id);
        Assert.Equal(after, write.Attempt.Status);
        Assert.Equal(actor, write.Attempt.ActorUid);
        Assert.Equal(actor == Checker ? Checker : null, write.Attempt.CheckerUid);
        Assert.Equal("Reason", write.Attempt.Reason);
    }

    [Fact]
    public void RequiresRejectionReasonAndCurrentPendingRevision()
    {
        var missingReason = Workflow.Change(Snapshot(), Checker, Request.Id, "reject", new(Revision, "  "));
        Assert.Equal(AccessOutcome.Invalid, missingReason.Outcome);
        var stale = Workflow.Change(Snapshot(), Checker, Request.Id, "approve", new(Revision - 1));
        Assert.Equal(AccessOutcome.Conflict, stale.Outcome);
        var closed = Workflow.Change(Snapshot("Published"), Checker, Request.Id, "approve", new(Revision));
        Assert.Equal(AccessOutcome.Conflict, closed.Outcome);
    }
}
