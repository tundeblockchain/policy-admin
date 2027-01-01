using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.Service.Underwriting;

internal enum LifePosition { First = 1, Second = 2 }

// Stable application outcome codes are independent of the original simulator's enum ordinals.
internal enum AssessmentOutcome
{
    Standard = 1,
    Rated = 2,
    Excluded = 3,
    EvidenceRequired = 4,
    Referred = 5,
    Postponed = 6,
    Declined = 7
}

internal enum AssessmentDisposition { Recorded = 1, ManualReview = 2 }

internal sealed record LifeSubmission(Guid SubmissionId, LifePosition Life, Guid ProductVersionId,
    Guid QuestionnaireVersionId, IReadOnlyList<QuestionAnswer> Answers);

internal sealed record AssessmentRule(string Code, int Position, string FieldCode, RuleOperator Operator,
    string Operand, AssessmentOutcome Outcome, string Reason);

internal sealed record AssessmentRules(Guid QuestionnaireVersionId, Guid RuleVersionId,
    IReadOnlyList<AssessmentRule> Rules)
{
    internal static AssessmentRules FromPublished(RuleVersion version) =>
        new(version.QuestionnaireVersionId, version.RuleVersionId, version.Rules.Select(rule =>
            new AssessmentRule(rule.Code, rule.Position, rule.FieldCode, rule.Operator, rule.Operand,
                TranslateOutcome(rule.Outcome), rule.Reason)).ToArray());

    internal static AssessmentOutcome TranslateOutcome(SimulationOutcome outcome) => outcome switch
    {
        SimulationOutcome.Accept => AssessmentOutcome.Standard,
        SimulationOutcome.Refer => AssessmentOutcome.Referred,
        SimulationOutcome.Decline => AssessmentOutcome.Declined,
        SimulationOutcome.Rated => AssessmentOutcome.Rated,
        SimulationOutcome.Excluded => AssessmentOutcome.Excluded,
        SimulationOutcome.EvidenceRequired => AssessmentOutcome.EvidenceRequired,
        SimulationOutcome.Postponed => AssessmentOutcome.Postponed,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome))
    };
}

internal sealed record MatchedRule(string Code, AssessmentOutcome Outcome, string Reason);

// The immutable submission owns the answers. Assessment summaries must not duplicate disclosure data.
internal sealed record LifeAssessment(Guid SubmissionId, LifePosition Life, Guid ProductVersionId,
    Guid QuestionnaireVersionId, Guid RuleVersionId, IReadOnlyList<MatchedRule> Matches,
    AssessmentOutcome Outcome, AssessmentDisposition Disposition);

internal sealed record AssessmentResult(LifeAssessment? Assessment, IReadOnlyList<QuestionnaireIssue> Issues,
    IReadOnlyList<QuestionAnswer>? VisibleAnswers = null);
