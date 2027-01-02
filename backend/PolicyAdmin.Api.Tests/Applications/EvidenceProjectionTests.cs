using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Underwriting;
using Xunit;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed class EvidenceProjectionTests
{
    private const int First = (int)LifePosition.First, Second = (int)LifePosition.Second;
    private static readonly DateOnly Due = new(2031, 1, 15);

    private static ApplicationRevisionRow Submit(int revision, string value)
    {
        ApplicationLifeRow Life(int life, string answer) => new(life,
            [new("trip", 1, ["A"]), new("trip", 2, [answer])], true, true, Guid.NewGuid(),
            (int)AssessmentOutcome.Referred, (int)AssessmentDisposition.ManualReview, []);
        return new(revision, Guid.NewGuid(), [Life(First, value), Life(Second, "B")], "staff", DateTimeOffset.UnixEpoch);
    }

    private static UnderwritingActionRow Action(ApplicationRevisionRow submission, int revision, int life,
        UnderwritingOperation operation = UnderwritingOperation.Request, int? related = null) =>
        new(revision, submission.SubmissionId!.Value, (int)operation, life, related, 1, Due, null,
            "Fictional request", null, null, "staff", DateTimeOffset.UnixEpoch, []);

    [Fact]
    public void OnlyChangedLifeNeedsReviewAndUnchangedRequestRetainsItsReminder()
    {
        var original = Submit(1, "B");
        var amendment = Submit(3, "C");
        Array.Reverse(amendment.Lives[1].Answers);
        var evidence = EvidenceProjection.FetchEvidence([amendment, original],
            [Action(original, 3, Second, UnderwritingOperation.Remind, 2),
             Action(original, 2, Second), Action(original, 1, First)]);
        Assert.Collection(evidence,
            first => Assert.True(first.NeedsReview),
            second => Assert.Equal(new EvidenceItem(2, Second, 1, Due, "Fictional request", false, 1), second));
    }

    [Fact]
    public void ConfirmationAppliesUntilThatLifeChangesAgain()
    {
        var original = Submit(1, "B");
        var amendment = Submit(3, "C");
        var reverted = Submit(5, "B");
        var request = Action(original, 1, First);
        var review = Action(amendment, 2, First, UnderwritingOperation.Review, 1);
        Assert.False(Assert.Single(EvidenceProjection.FetchEvidence([original, amendment], [review, request])).NeedsReview);
        Assert.True(Assert.Single(EvidenceProjection.FetchEvidence([original, reverted, amendment], [request, review])).NeedsReview);
        Assert.True(Assert.Single(EvidenceProjection.FetchEvidence([original, reverted, amendment], [request])).NeedsReview);
    }

    [Fact]
    public void DraftSuppressesWorkAndReceivedRequestsRemainClosed()
    {
        var original = Submit(1, "B");
        var request = Action(original, 1, First);
        var draft = original with { Revision = 2, SubmissionId = null };
        Assert.Empty(EvidenceProjection.FetchEvidence([draft, original], [request]));
        Assert.Empty(EvidenceProjection.FetchEvidence([original, Submit(3, "C")],
            [request, Action(original, 2, First, UnderwritingOperation.Receive, 1)]));
    }
}
