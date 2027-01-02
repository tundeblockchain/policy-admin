using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Underwriting;
using Xunit;
using static PolicyAdmin.Service.Underwriting.AssessmentOutcome;
using static PolicyAdmin.Service.Underwriting.CombinedDecisionRules;

namespace PolicyAdmin.Api.Tests.Underwriting;

public sealed class CombinedDecisionTests
{
    private static readonly Guid Submission = Guid.NewGuid();

    private static CombinedLifeDecision First(AssessmentOutcome outcome) =>
        new(Submission, LifePosition.First, outcome, AssessmentDisposition.Recorded, false, false);

    private static CombinedLifeDecision Second(AssessmentOutcome outcome) =>
        First(outcome) with { Life = LifePosition.Second };

    [Fact]
    public void EvaluatesEachSingleLifeOutcome()
    {
        (AssessmentOutcome outcome, CombinedDecision expected)[] cases =
        [
            (Standard, CombinedDecision.StandardOffer),
            (Rated, CombinedDecision.RevisedPremiumOffer),
            (Referred, CombinedDecision.AwaitingUnderwriting),
            (EvidenceRequired, CombinedDecision.AwaitingUnderwriting),
            (Postponed, CombinedDecision.Postponed),
            (Declined, CombinedDecision.Declined),
            (Excluded, CombinedDecision.RevisedPremiumOffer)
        ];
        foreach (var (outcome, expected) in cases)
            Assert.Equal(expected, CombineLifeDecisions(Submission, CoverBasis.Single, First(outcome)));
    }

    [Fact]
    public void JointOutcomeIsIndependentOfApplicantAndProcessingOrder()
    {
        (AssessmentOutcome left, AssessmentOutcome right, CombinedDecision expected)[] cases =
        [
            (Standard, Standard, CombinedDecision.StandardOffer),
            (Standard, Rated, CombinedDecision.RevisedPremiumOffer),
            (Rated, Rated, CombinedDecision.RevisedPremiumOffer),
            (Standard, Referred, CombinedDecision.AwaitingUnderwriting),
            (Standard, Declined, CombinedDecision.Declined),
            (Standard, Postponed, CombinedDecision.Postponed),
            (Standard, EvidenceRequired, CombinedDecision.AwaitingUnderwriting),
            (Standard, Excluded, CombinedDecision.RevisedPremiumOffer),
            (Excluded, Excluded, CombinedDecision.RevisedPremiumOffer),
            (Rated, Excluded, CombinedDecision.RevisedPremiumOffer),
            (Excluded, Postponed, CombinedDecision.Unresolved),
            (Rated, Declined, CombinedDecision.Unresolved),
            (Postponed, Declined, CombinedDecision.Declined)
        ];
        foreach (var (left, right, expected) in cases)
        {
            Assert.Equal(expected, Joint(First(left), Second(right)));
            Assert.Equal(expected, Joint(Second(right), First(left)));
            Assert.Equal(expected, Joint(First(right), Second(left)));
            Assert.Equal(expected, Joint(Second(left), First(right)));
        }
    }

    [Fact]
    public void OutstandingWorkBlocksOffersAndManualDeclinesRemainPending()
    {
        CombinedLifeDecision[] pending =
        [
            First(Standard) with { EvidencePending = true },
            First(Rated) with { ApprovalPending = true },
            First(Declined) with { Disposition = AssessmentDisposition.ManualReview }
        ];
        foreach (var life in pending)
        {
            Assert.Equal(CombinedDecision.AwaitingUnderwriting, CombineLifeDecisions(Submission, CoverBasis.Single, life));
            Assert.Equal(CombinedDecision.AwaitingUnderwriting, Joint(Second(Standard), life));
            Assert.Equal(CombinedDecision.AwaitingUnderwriting, Joint(Second(Postponed), life));
        }
    }

    [Fact]
    public void RejectsMissingDuplicateStaleAndInvalidInputs()
    {
        var first = First(Standard);
        var second = Second(Standard);
        Assert.Equal(CombinedDecision.Unresolved, Joint(first));
        Assert.Equal(CombinedDecision.Unresolved, Joint(first, first));
        Assert.Equal(CombinedDecision.Unresolved, Joint(first, second with { SubmissionId = Guid.NewGuid() }));
        Assert.Equal(CombinedDecision.Unresolved, Joint(first, second with { Outcome = default }));
        Assert.Equal(CombinedDecision.Unresolved, Joint(first, second with { Disposition = default }));
        Assert.Equal(CombinedDecision.Unresolved, Joint(first, second with { Life = default }));
        Assert.Equal(CombinedDecision.Unresolved, CombineLifeDecisions(Submission, CoverBasis.Single, second));
        Assert.Equal(CombinedDecision.Unresolved, CombineLifeDecisions(Submission, CoverBasis.Single, first, second));
        Assert.Equal(CombinedDecision.Unresolved, CombineLifeDecisions(Guid.Empty, CoverBasis.Single,
            first with { SubmissionId = Guid.Empty }));
    }

    private static CombinedDecision Joint(params CombinedLifeDecision[] lives) =>
        CombineLifeDecisions(Submission, CoverBasis.JointFirstDeath, lives);
}
