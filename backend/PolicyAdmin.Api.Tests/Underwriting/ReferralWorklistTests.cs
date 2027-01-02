using System.Data;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Underwriting;
using Xunit;

namespace PolicyAdmin.Api.Tests.Underwriting;

public sealed class ReferralWorklistTests
{
    private static ApplicationLifeRow Life(AssessmentOutcome outcome,
        AssessmentDisposition disposition = AssessmentDisposition.Recorded, LifePosition life = LifePosition.First) =>
        new((int)life, [new("flag", 0, ["Synthetic answer"])], true, true, Guid.NewGuid(),
            (int)outcome, (int)disposition, [new("rule", (int)outcome, "Synthetic reason")]);

    private static ApplicationRevisionRow Submitted(params ApplicationLifeRow[] lives) =>
        new(1, Guid.NewGuid(), lives, "tester", DateTimeOffset.UnixEpoch);

    [Fact]
    public void JointSubmissionKeepsSeparateWorkForEachLife()
    {
        var submission = Submitted(
            Life(AssessmentOutcome.EvidenceRequired, life: LifePosition.Second),
            Life(AssessmentOutcome.Referred, AssessmentDisposition.ManualReview));
        var id = submission.SubmissionId!.Value;

        Assert.Collection(ReferralWorklist.ProjectCurrentWork([submission]),
            first => Assert.Equal(new ReferralWorkItem(id, LifePosition.First, ReferralReason.Referred), first),
            second => Assert.Equal(new ReferralWorkItem(id, LifePosition.Second, ReferralReason.EvidenceRequired), second));
    }

    [Fact]
    public void OnlyTheReferredLifeEntersTheQueueInEitherPosition()
    {
        foreach (var position in new[] { LifePosition.First, LifePosition.Second })
        {
            var other = position == LifePosition.First ? LifePosition.Second : LifePosition.First;
            var submission = Submitted(
                Life(AssessmentOutcome.Standard, life: other),
                Life(AssessmentOutcome.Referred, AssessmentDisposition.ManualReview, position));
            var item = Assert.Single(ReferralWorklist.ProjectCurrentWork([submission]));
            Assert.Equal(position, item.Life);
            Assert.Equal(ReferralReason.Referred, item.Reason);
        }
    }

    [Fact]
    public void OnlyManualDeclinesNeedReview()
    {
        var submission = Submitted(Life(AssessmentOutcome.Declined),
            Life(AssessmentOutcome.Declined, AssessmentDisposition.ManualReview, LifePosition.Second));
        var item = Assert.Single(ReferralWorklist.ProjectCurrentWork([submission]));
        Assert.Equal(LifePosition.Second, item.Life);
        Assert.Equal(ReferralReason.DeclineReview, item.Reason);
    }

    [Fact]
    public void UnsubmittedAmendmentSuppressesOldWorkUntilReassessment()
    {
        var original = Submitted(Life(AssessmentOutcome.EvidenceRequired));
        var draft = original with { Revision = 2, SubmissionId = null };
        var revised = Submitted(Life(AssessmentOutcome.Referred, AssessmentDisposition.ManualReview))
            with { Revision = 3 };

        Assert.Empty(ReferralWorklist.ProjectCurrentWork([]));
        Assert.Empty(ReferralWorklist.ProjectCurrentWork([original, draft]));
        var item = Assert.Single(ReferralWorklist.ProjectCurrentWork([draft, revised, original]));
        Assert.Equal(revised.SubmissionId, item.SubmissionId);
        Assert.Equal(ReferralReason.Referred, item.Reason);
    }

    [Fact]
    public void OtherRecordedOutcomesDoNotRaiseWork()
    {
        AssessmentOutcome[] outcomes = [AssessmentOutcome.Standard, AssessmentOutcome.Rated,
            AssessmentOutcome.Excluded, AssessmentOutcome.Postponed];
        foreach (var outcome in outcomes)
            Assert.Empty(ReferralWorklist.ProjectCurrentWork([Submitted(Life(outcome))]));
    }

    [Fact]
    public void InvalidSubmittedRowsCannotSilentlyClearWork()
    {
        var life = Life(AssessmentOutcome.EvidenceRequired);
        ApplicationLifeRow[] invalid = [life with { Life = int.MaxValue }, life with { Outcome = int.MaxValue },
            life with { Disposition = null }, life with { Outcome = (int)AssessmentOutcome.Referred }];
        foreach (var row in invalid)
            Assert.Throws<DataException>(() => ReferralWorklist.ProjectCurrentWork([Submitted(row)]));
        Assert.Throws<DataException>(() => ReferralWorklist.ProjectCurrentWork([Submitted(life, life)]));
    }
}
