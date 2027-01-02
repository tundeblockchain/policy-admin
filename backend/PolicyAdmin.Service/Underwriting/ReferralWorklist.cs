using System.Data;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Underwriting;

internal enum ReferralReason { Referred = 1, EvidenceRequired = 2, DeclineReview = 3 }

// Keep the worklist separate from protected answers, matched rules and internal notes.
internal sealed record ReferralWorkItem(Guid SubmissionId, LifePosition Life, ReferralReason Reason);

internal static class ReferralWorklist
{
    internal static IReadOnlyList<ReferralWorkItem> ProjectCurrentWork(IEnumerable<ApplicationRevisionRow> history)
    {
        // Select the newest save first. An unsubmitted amendment supersedes the old submission.
        var current = history.MaxBy(row => row.Revision);
        if (current?.SubmissionId is not Guid submission)
            return [];

        if (submission == Guid.Empty || current.Lives.Length == 0)
            throw new DataException("Invalid application submission.");

        List<ReferralWorkItem> work = [];
        HashSet<LifePosition> positions = [];
        foreach (var row in current.Lives.OrderBy(row => row.Life))
        {
            var life = (LifePosition)row.Life;
            if (!Enum.IsDefined(life) || !positions.Add(life))
                throw new DataException("Invalid or duplicate life position.");

            if (IdentifyReferralReason(row) is { } reason)
                work.Add(new(submission, life, reason));
        }
        return work;
    }

    private static ReferralReason? IdentifyReferralReason(ApplicationLifeRow row)
    {
        // Use the saved disposition. A change in automatic decline settings cannot rewrite earlier work.
        return ((AssessmentOutcome?)row.Outcome, (AssessmentDisposition?)row.Disposition) switch
        {
            (AssessmentOutcome.Referred, AssessmentDisposition.ManualReview) => ReferralReason.Referred,
            (AssessmentOutcome.EvidenceRequired, AssessmentDisposition.Recorded) => ReferralReason.EvidenceRequired,
            (AssessmentOutcome.Declined, AssessmentDisposition.ManualReview) => ReferralReason.DeclineReview,
            (AssessmentOutcome.Standard or AssessmentOutcome.Rated or AssessmentOutcome.Excluded or
                AssessmentOutcome.Postponed or AssessmentOutcome.Declined, AssessmentDisposition.Recorded) => null,
            _ => throw new DataException("Invalid assessment outcome or disposition.")
        };
    }
}
