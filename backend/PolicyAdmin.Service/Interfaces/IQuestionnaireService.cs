using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.Service.Interfaces;

public interface IQuestionnaireService
{
    QuestionnaireIssue? ValidateQuestionnaire(QuestionnaireVersion questionnaire);

    QuestionnaireIssue? ValidateRuleVersion(QuestionnaireVersion questionnaire, RuleVersion rules);

    QuestionnairePreview PreviewQuestionnaire(QuestionnaireVersion questionnaire, IReadOnlyList<QuestionAnswer> answers);

    SimulationResult SimulateUnderwriting(QuestionnaireVersion questionnaire, RuleVersion rules,
        string scenario, IReadOnlyList<QuestionAnswer> answers);
}
