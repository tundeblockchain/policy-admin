namespace PolicyAdmin.Service.Questionnaires;

public enum QuestionKind
{
    YesNo, SingleChoice, MultipleChoice, Text, Number, Currency, Date, Attachment, RepeatableGroup
}

public enum RuleOperator { Equal, LessThan, LessThanOrEqual, GreaterThan, GreaterThanOrEqual }

// Keep the original three values and wire names compatible with saved authoring scenarios.
public enum SimulationOutcome
{
    Accept = 0, Refer = 1, Decline = 2, Rated = 3, Excluded = 4, EvidenceRequired = 5, Postponed = 6
}

public sealed record QuestionnaireVersion(Guid ProductVersionId, Guid QuestionnaireVersionId,
    IReadOnlyList<QuestionField> Fields);

public sealed record QuestionField(string Code, int Position, string Label, QuestionKind Kind, bool Required,
    IReadOnlyList<string> Options, string? ParentCode = null, string? VisibleWhenCode = null,
    string? VisibleWhenValue = null);

public sealed record RuleVersion(Guid QuestionnaireVersionId, Guid RuleVersionId, IReadOnlyList<UnderwritingRule> Rules);

public sealed record UnderwritingRule(string Code, int Position, string FieldCode, RuleOperator Operator,
    string Operand, SimulationOutcome Outcome, string Reason);

// Root fields use occurrence zero. Group answers hold a count, children are numbered from one.
public sealed record QuestionAnswer(string FieldCode, int Occurrence, IReadOnlyList<string> Values);

public sealed record VisibleQuestion(string FieldCode, int Occurrence);

[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<QuestionnaireIssueKind>))]
public enum QuestionnaireIssueKind { Configuration, Rules, InvalidAnswer, Required, ExpansionLimit, Scenario }

public sealed record QuestionnaireIssue(QuestionnaireIssueKind Kind, string? Code = null, int? Occurrence = null);

public sealed record QuestionnairePreview(IReadOnlyList<VisibleQuestion> Visible,
    IReadOnlyList<QuestionAnswer> Answers, IReadOnlyList<QuestionnaireIssue> Issues);

public sealed record UnderwritingSimulation(Guid SimulationId, Guid ProductVersionId, Guid QuestionnaireVersionId,
    Guid RuleVersionId, string Scenario, SimulationOutcome Outcome, IReadOnlyList<string> MatchedRuleCodes,
    IReadOnlyList<QuestionAnswer> Answers);

public sealed record SimulationResult(UnderwritingSimulation? Simulation, IReadOnlyList<QuestionnaireIssue> Issues);
