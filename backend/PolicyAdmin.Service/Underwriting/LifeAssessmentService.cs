using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Questionnaires;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Underwriting;

internal sealed class LifeAssessmentService(IQuestionnaireService questionnaires, bool automaticDecline = false)
{
    // Use the publication event sequence, not authoring dates or list order. Run again for amendments.
    internal static Guid? LatestPublishedRules(IEnumerable<QuestionnairePublicationRow> publications, Guid formId)
    {
        const string published = "Published";
        return publications.Where(row => row.QuestionnaireVersionId == formId &&
            row.Status == published).MaxBy(row => row.Revision)?.RuleVersionId;
    }

    internal AssessmentResult AssessSubmission(LifeSubmission submission, QuestionnaireVersion form,
        IEnumerable<QuestionnairePublicationRow> publications, IReadOnlyList<AssessmentRules> definitions)
    {
        var latest = LatestPublishedRules(publications, submission.QuestionnaireVersionId);
        var candidates = definitions.Where(version => version.RuleVersionId == latest &&
            version.QuestionnaireVersionId == submission.QuestionnaireVersionId).Take(2).ToArray();
        if (candidates is not [var rules])
            return new(null, [new(QuestionnaireIssueKind.Rules)]);

        return AssessLife(submission, form, rules);
    }

    internal AssessmentResult AssessLife(LifeSubmission submission, QuestionnaireVersion form, AssessmentRules rules)
    {
        if (submission.SubmissionId == Guid.Empty || !Enum.IsDefined(submission.Life) ||
            submission.ProductVersionId != form.ProductVersionId ||
            submission.QuestionnaireVersionId != form.QuestionnaireVersionId)
            return new(null, [new(QuestionnaireIssueKind.Configuration)]);

        if (rules.Rules is null || rules.Rules.Any(rule => rule is null || !Enum.IsDefined(rule.Outcome)))
            return new(null, [new(QuestionnaireIssueKind.Rules)]);

        var predicates = new RuleVersion(rules.QuestionnaireVersionId, rules.RuleVersionId,
            rules.Rules.Select(ForSimulation).ToArray());
        var result = questionnaires.SimulateUnderwriting(form, predicates, nameof(AssessLife), submission.Answers);
        if (result.Simulation is not { } simulation)
            return new(null, result.Issues);

        var byCode = rules.Rules.ToDictionary(rule => rule.Code, StringComparer.Ordinal);
        var matches = simulation.MatchedRuleCodes.Select(code =>
            new MatchedRule(code, byCode[code].Outcome, byCode[code].Reason)).ToArray();
        var outcome = AssessmentRules.TranslateOutcome(simulation.Outcome);
        var disposition = outcome switch
        {
            AssessmentOutcome.Referred => AssessmentDisposition.ManualReview,
            AssessmentOutcome.Declined when !automaticDecline => AssessmentDisposition.ManualReview,
            _ => AssessmentDisposition.Recorded
        };
        return new(new(submission.SubmissionId, submission.Life, simulation.ProductVersionId,
            simulation.QuestionnaireVersionId, simulation.RuleVersionId, Array.AsReadOnly(matches),
            outcome, disposition), [], simulation.Answers);
    }

    // Simulation and live assessments follow the same visibility, matching and priority rules.
    private static UnderwritingRule ForSimulation(AssessmentRule rule) =>
        new(rule.Code, rule.Position, rule.FieldCode, rule.Operator, rule.Operand, rule.Outcome switch
        {
            AssessmentOutcome.Standard => SimulationOutcome.Accept,
            AssessmentOutcome.Declined => SimulationOutcome.Decline,
            AssessmentOutcome.Referred => SimulationOutcome.Refer,
            AssessmentOutcome.Rated => SimulationOutcome.Rated,
            AssessmentOutcome.Excluded => SimulationOutcome.Excluded,
            AssessmentOutcome.EvidenceRequired => SimulationOutcome.EvidenceRequired,
            AssessmentOutcome.Postponed => SimulationOutcome.Postponed,
            _ => throw new ArgumentOutOfRangeException(nameof(rule))
        }, rule.Reason);
}
