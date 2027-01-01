using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.Service.Underwriting;

internal static class ApplicationAssessment
{
    // Called after declarations and consent have been validated against the submitted life.
    internal static ApplicationLifeRow? AssessSubmission(IQuestionnaireService engine, Guid submissionId,
        int life, QuestionnaireRow form, IReadOnlyList<QuestionAnswer> answers,
        QuestionnairePublicationRow[] publications, RuleVersionRow[] rules, bool automaticDecline = false)
    {
        var formId = form.QuestionnaireVersionId;
        var questionnaire = QuestionnaireCatalogService.MapFields(form.ProductVersionId, formId, form.Fields);
        var latest = LifeAssessmentService.LatestPublishedRules(publications, formId);
        var candidates = rules.Where(r => r.QuestionnaireVersionId == formId && r.RuleVersionId == latest)
            .Take(2).ToArray();
        if (questionnaire is null || candidates is not [var row])
            return null;

        var version = QuestionnaireCatalogService.MapRules(formId, row.RuleVersionId, row.Rules);
        if (version is null)
            return null;

        var submission = new LifeSubmission(submissionId, (LifePosition)life, form.ProductVersionId, formId, answers);
        var service = new LifeAssessmentService(engine, automaticDecline);
        var result = service.AssessLife(submission, questionnaire, AssessmentRules.FromPublished(version));
        if (result.Assessment is not { } assessment || result.VisibleAnswers is not { } visible)
            return null;

        // Store exactly the visible answers used for matching, never stale hidden answers.
        var snapshot = visible.Select(a => new SimulationAnswerRow(a.FieldCode, a.Occurrence, a.Values.ToArray()));
        var matches = assessment.Matches.Select(m => new ApplicationMatchRow(m.Code, (int)m.Outcome, m.Reason));
        return new(life, snapshot.ToArray(), true, true, assessment.RuleVersionId, (int)assessment.Outcome,
            (int)assessment.Disposition, matches.ToArray());
    }
}
