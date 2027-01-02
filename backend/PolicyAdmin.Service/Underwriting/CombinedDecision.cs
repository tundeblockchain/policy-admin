using PolicyAdmin.Service.Products;

namespace PolicyAdmin.Service.Underwriting;

public enum CombinedDecision
{
    Unresolved = 1,
    AwaitingUnderwriting = 2,
    StandardOffer = 3,
    RevisedPremiumOffer = 4,
    Postponed = 5,
    Declined = 6
}

// Resolve each life from the current submission, including any outstanding work, before combining.
internal sealed record CombinedLifeDecision(Guid SubmissionId, LifePosition Life, AssessmentOutcome Outcome,
    AssessmentDisposition Disposition, bool EvidencePending, bool ApprovalPending);

internal static class CombinedDecisionRules
{
    // This classification cannot issue a policy or create an offer without validated terms and pricing.
    internal static CombinedDecision CombineLifeDecisions(Guid submissionId, CoverBasis basis,
        params ReadOnlySpan<CombinedLifeDecision> lives)
    {
        if (submissionId == Guid.Empty)
            return CombinedDecision.Unresolved;

        var complete = basis switch
        {
            CoverBasis.Single => lives is [{ Life: LifePosition.First }],
            CoverBasis.JointFirstDeath => lives is [{ Life: LifePosition.First }, { Life: LifePosition.Second }]
                or [{ Life: LifePosition.Second }, { Life: LifePosition.First }],
            _ => false
        };
        if (!complete)
            return CombinedDecision.Unresolved;

        var pending = false;
        foreach (var life in lives)
        {
            if (life.SubmissionId != submissionId ||
                !Enum.IsDefined(life.Outcome) || !Enum.IsDefined(life.Disposition))
                return CombinedDecision.Unresolved;

            pending |= life.EvidencePending || life.ApprovalPending ||
                life.Disposition == AssessmentDisposition.ManualReview ||
                life.Outcome is AssessmentOutcome.Referred or AssessmentOutcome.EvidenceRequired;
        }

        if (pending)
            return CombinedDecision.AwaitingUnderwriting;

        // Standard is neutral in each agreed pair. Two ratings still require revised pricing.
        var first = lives[0].Outcome;
        var last = lives[^1].Outcome;
        // Only a final decline outranks postponement. Reviews were handled above.
        if ((first, last) is (AssessmentOutcome.Declined, AssessmentOutcome.Postponed)
            or (AssessmentOutcome.Postponed, AssessmentOutcome.Declined))
            return CombinedDecision.Declined;
        // Eligibility alone cannot present terms. Pricing verifies each exclusion and loading.
        if (first is AssessmentOutcome.Rated or AssessmentOutcome.Excluded &&
            last is AssessmentOutcome.Rated or AssessmentOutcome.Excluded)
            return CombinedDecision.RevisedPremiumOffer;
        if (basis == CoverBasis.JointFirstDeath && first != AssessmentOutcome.Standard && last != AssessmentOutcome.Standard)
            return CombinedDecision.Unresolved;

        var decision = first == AssessmentOutcome.Standard ? last : first;
        return decision switch
        {
            AssessmentOutcome.Standard => CombinedDecision.StandardOffer,
            AssessmentOutcome.Rated or AssessmentOutcome.Excluded => CombinedDecision.RevisedPremiumOffer,
            AssessmentOutcome.Declined => CombinedDecision.Declined,
            AssessmentOutcome.Postponed => CombinedDecision.Postponed,
            _ => CombinedDecision.Unresolved
        };
    }
}
