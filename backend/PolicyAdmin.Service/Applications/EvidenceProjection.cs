using System.Data;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Applications;

internal static class EvidenceProjection
{
    internal static EvidenceItem[] FetchEvidence(ApplicationRevisionRow[] history, UnderwritingActionRow[] actions)
    {
        if (history.MaxBy(row => row.Revision)?.SubmissionId is null)
            return [];

        // A temporary draft is not a new underwriting assessment. Compare submitted snapshots only.
        var submissions = history.Where(row => row.SubmissionId.HasValue).OrderBy(row => row.Revision).ToArray();
        var revisionById = submissions.ToDictionary(row => row.SubmissionId!.Value, row => row.Revision);
        var latestChange = new Dictionary<int, int>();
        var previous = new Dictionary<int, ApplicationLifeRow>();
        foreach (var submission in submissions)
        {
            foreach (var life in submission.Lives)
            {
                if (!previous.TryGetValue(life.Life, out var prior) || !SameAnswers(prior.Answers, life.Answers))
                    latestChange[life.Life] = submission.Revision;
                previous[life.Life] = life;
            }
        }

        var updates = actions.Where(a => a.RelatedRevision.HasValue).ToLookup(a => a.RelatedRevision!.Value);
        var requests = actions.Where(a => a.Kind == (int)UnderwritingOperation.Request).OrderBy(a => a.Revision);
        List<EvidenceItem> outstanding = [];
        foreach (var request in requests)
        {
            var followUps = updates[request.Revision];
            if (followUps.Any(a => a.Kind == (int)UnderwritingOperation.Receive))
                continue;

            if (request.Life is not int life || request.Category is not int category ||
                request.DueDate is not DateOnly due || string.IsNullOrWhiteSpace(request.Reason))
                throw new DataException("Incomplete evidence request.");

            // A review confirms this request against one submission. A later change reopens review,
            // even if an applicant eventually returns to the original answers.
            var confirmed = followUps.Where(a => a.Kind == (int)UnderwritingOperation.Review)
                .MaxBy(a => a.Revision) ?? request;
            if (!revisionById.TryGetValue(confirmed.SubmissionId, out var reviewedAt) ||
                !latestChange.TryGetValue(life, out var changedAt))
                throw new DataException("Evidence does not match the submission history.");

            outstanding.Add(new(request.Revision, life, category, due, request.Reason, changedAt > reviewedAt,
                followUps.Count(a => a.Kind == (int)UnderwritingOperation.Remind)));
        }
        return outstanding.ToArray();
    }

    private static bool SameAnswers(SimulationAnswerRow[] previous, SimulationAnswerRow[] current)
    {
        if (previous.Length != current.Length)
            return false;

        // Repeating groups use the same field code in multiple occurrences.
        var values = previous.ToDictionary(a => (a.FieldCode, a.Occurrence), a => a.Values);
        return current.All(a => values.TryGetValue((a.FieldCode, a.Occurrence), out var prior) &&
            prior.SequenceEqual(a.Values, StringComparer.Ordinal));
    }
}
