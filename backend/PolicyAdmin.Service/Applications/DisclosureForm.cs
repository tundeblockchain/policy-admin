using System.Data;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Questionnaires;
using PolicyAdmin.Service.Underwriting;

namespace PolicyAdmin.Service.Applications;

internal sealed class DisclosureForm(IQuestionnaireService engine, QuestionnaireVersion version,
    QuestionnaireRow form, int[] positions)
{
    internal QuestionnairePreview Preview(IReadOnlyList<QuestionAnswer> answers) =>
        engine.PreviewQuestionnaire(version, answers);

    internal bool CanSubmit(ApplicationRevisionRow? current) =>
        current is { SubmissionId: null } && positions.All(position =>
            current.Lives.SingleOrDefault(l => l.Life == position) is { Declaration: true, Consent: true } life &&
            Preview(Restore(life)).Issues.Count == 0);

    internal ApplicationLifeRow[]? ReplaceLife(ApplicationRevisionRow? current, DisclosureRequest request)
    {
        if (request.Answers is null || request.Life is not int life)
            return null;

        var preview = Preview(request.Answers);
        // Attachments require ownership checks before they can be accepted as evidence.
        if (preview.Issues.Any(i => i.Kind != QuestionnaireIssueKind.Required) ||
            version.Fields.Any(f => f.Kind == QuestionKind.Attachment && preview.Answers.Any(a => a.FieldCode == f.Code)))
            return null;

        var answers = preview.Answers.Select(a => new SimulationAnswerRow(a.FieldCode, a.Occurrence, a.Values.ToArray()));
        var edited = new ApplicationLifeRow(life, answers.ToArray(), request.Declared, request.Consented,
            null, null, null, []);
        // Reconfirm only the edited life. Assessments belong exclusively to immutable submissions.
        return (current?.Lives ?? []).Where(l => l.Life != life)
            .Select(l => l with { RuleVersionId = null, Outcome = null, Disposition = null, Matches = [] })
            .Append(edited).OrderBy(l => l.Life).ToArray();
    }

    internal DisclosureSummary Render(ApplicationRevisionRow[] history, bool medical, DisclosureRequest? preview)
    {
        var current = history.FirstOrDefault();
        var lives = positions.Select(position =>
        {
            var saved = current?.Lives.SingleOrDefault(l => l.Life == position);
            // Visibility and validation can disclose medical details too. Recompute from permitted answers only.
            var entered = preview?.Life == position;
            var visible = Preview(entered ? preview!.Answers ?? [] : medical && saved != null ? Restore(saved) : []);
            return new LifeDisclosure(position, visible.Answers, visible.Visible, visible.Issues,
                entered ? preview!.Declared : saved?.Declaration ?? false,
                entered ? preview!.Consented : saved?.Consent ?? false, saved != null);
        });
        var submissions = history.Where(r => r.SubmissionId.HasValue).Reverse().Select((r, index) =>
            new DisclosureSubmission(index + 1, r.DateModified, medical ? r.Lives.Select(MapAssessment).ToArray() : []));
        return new(current?.Revision ?? 0, medical, preview is null && CanSubmit(current),
            form.Fields, lives.ToArray(), submissions.Reverse().ToArray());
    }

    internal static QuestionAnswer[] Restore(ApplicationLifeRow row) =>
        row.Answers.Select(a => new QuestionAnswer(a.FieldCode, a.Occurrence, a.Values)).ToArray();

    private static DisclosureAssessment MapAssessment(ApplicationLifeRow row)
    {
        if (row.Outcome is not int outcome || !Enum.IsDefined((AssessmentOutcome)outcome) ||
            row.Disposition is not int disposition || !Enum.IsDefined((AssessmentDisposition)disposition))
            throw new DataException("Invalid assessment code.");

        return new(row.Life, ((AssessmentOutcome)outcome).ToString(),
            disposition == (int)AssessmentDisposition.ManualReview);
    }
}
