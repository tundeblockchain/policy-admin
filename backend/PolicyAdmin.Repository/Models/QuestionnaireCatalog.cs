namespace PolicyAdmin.Repository.Models;

public sealed record QuestionFieldRow(string Code, int Position, string Label, string Kind, bool Required,
    string[] Options, string? ParentCode, string? VisibleWhenCode, string? VisibleWhenValue);

public sealed record QuestionnaireRow(Guid ProductVersionId, Guid QuestionnaireVersionId,
    QuestionFieldRow[] Fields, string ChangedBy, DateTime DateModified);

public sealed record RuleRow(string Code, int Position, string FieldCode, string Operator,
    string Operand, string Outcome, string Reason);

public sealed record RuleVersionRow(Guid QuestionnaireVersionId, Guid RuleVersionId,
    RuleRow[] Rules, string ChangedBy, DateTime DateModified);

public sealed record SimulationAnswerRow(string FieldCode, int Occurrence, string[] Values);

public sealed record SimulationRow(Guid SimulationId, Guid ProductVersionId, Guid QuestionnaireVersionId,
    Guid RuleVersionId, string Scenario, string Outcome, string[] MatchedRuleCodes,
    SimulationAnswerRow[] Answers, string ChangedBy, DateTime DateModified);

public sealed record QuestionnaireCatalog(QuestionnaireRow[] Questionnaires, RuleVersionRow[] Rules,
    SimulationRow[] Simulations);

public abstract record QuestionnaireWrite;
public sealed record SaveQuestionnaire(Guid QuestionnaireVersionId, QuestionFieldRow[] Fields) : QuestionnaireWrite;
public sealed record SaveRules(Guid QuestionnaireVersionId, Guid RuleVersionId, RuleRow[] Rules) : QuestionnaireWrite;
public sealed record SaveSimulation(Guid SimulationId, Guid QuestionnaireVersionId, Guid RuleVersionId,
    string Scenario, string Outcome, string[] MatchedRuleCodes, SimulationAnswerRow[] Answers) : QuestionnaireWrite;
