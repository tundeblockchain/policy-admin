using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Service.Questionnaires;

public sealed class QuestionnaireService : IQuestionnaireService
{
    public QuestionnaireIssue? ValidateQuestionnaire(QuestionnaireVersion questionnaire)
    {
        if (questionnaire.ProductVersionId == Guid.Empty || questionnaire.QuestionnaireVersionId == Guid.Empty ||
            questionnaire.Fields is not { Count: > 0 } || questionnaire.Fields.Any(field => field is null))
            return new(QuestionnaireIssueKind.Configuration);

        Dictionary<string, QuestionField> earlier = new(StringComparer.Ordinal);
        HashSet<int> positions = [];
        HashSet<string> emptyGroups = [];
        foreach (var field in questionnaire.Fields.OrderBy(field => field.Position))
        {
            if (!QuestionValues.IsCode(field.Code) || !QuestionValues.IsText(field.Label) ||
                !Enum.IsDefined(field.Kind) || !positions.Add(field.Position) ||
                !ValidOptions(field) || !ValidDependency(field, earlier) || !earlier.TryAdd(field.Code, field))
                return new(QuestionnaireIssueKind.Configuration, field.Code);

            if (field.Kind == QuestionKind.RepeatableGroup)
                emptyGroups.Add(field.Code);
            if (field.ParentCode is { } parent)
                emptyGroups.Remove(parent);
        }
        if (emptyGroups.Count > 0)
            return new(QuestionnaireIssueKind.Configuration, emptyGroups.First());

        return null;
    }

    private static bool ValidOptions(QuestionField field)
    {
        if (field.Kind is not (QuestionKind.SingleChoice or QuestionKind.MultipleChoice))
            return field.Options is { Count: 0 };

        return field.Options is { Count: > 0 } && field.Options.All(QuestionValues.IsCode) &&
            field.Options.Distinct(StringComparer.Ordinal).Count() == field.Options.Count;
    }

    private static bool ValidDependency(QuestionField field, Dictionary<string, QuestionField> earlier)
    {
        if (field.ParentCode is { } parent &&
            (field.Kind == QuestionKind.RepeatableGroup || !earlier.TryGetValue(parent, out var group) ||
                group.Kind != QuestionKind.RepeatableGroup))
            return false;

        if (field.VisibleWhenCode is null)
            return field.VisibleWhenValue is null;

        return earlier.TryGetValue(field.VisibleWhenCode, out var source) &&
            (source.ParentCode is null || source.ParentCode == field.ParentCode) &&
            field.VisibleWhenValue is { } value && QuestionValues.ValidValue(source, value);
    }

    public QuestionnaireIssue? ValidateRuleVersion(QuestionnaireVersion questionnaire, RuleVersion rules)
    {
        if (ValidateQuestionnaire(questionnaire) is { } issue)
            return issue;
        if (rules.RuleVersionId == Guid.Empty || rules.QuestionnaireVersionId != questionnaire.QuestionnaireVersionId ||
            rules.Rules is null)
            return new(QuestionnaireIssueKind.Rules);

        var fields = questionnaire.Fields.ToDictionary(field => field.Code);
        HashSet<int> positions = [];
        HashSet<string> codes = [];
        foreach (var rule in rules.Rules)
        {
            if (rule is null || !QuestionValues.IsCode(rule.Code) || !codes.Add(rule.Code) ||
                !positions.Add(rule.Position) || !QuestionValues.IsText(rule.Reason) ||
                !Enum.IsDefined(rule.Operator) || !Enum.IsDefined(rule.Outcome) ||
                !QuestionValues.IsCode(rule.FieldCode) || !fields.TryGetValue(rule.FieldCode, out var field) ||
                !QuestionValues.ValidValue(field, rule.Operand) ||
                (rule.Operator != RuleOperator.Equal && field.Kind is not (QuestionKind.Number or
                    QuestionKind.Currency or QuestionKind.Date or QuestionKind.RepeatableGroup)))
                return new(QuestionnaireIssueKind.Rules, rule?.Code);
        }

        return null;
    }

    public QuestionnairePreview PreviewQuestionnaire(QuestionnaireVersion questionnaire, IReadOnlyList<QuestionAnswer> answers)
    {
        if (ValidateQuestionnaire(questionnaire) is { } issue)
            return new([], [], [issue]);

        return QuestionVisibility.Evaluate(questionnaire.Fields, answers);
    }

    public SimulationResult SimulateUnderwriting(QuestionnaireVersion questionnaire, RuleVersion rules,
        string scenario, IReadOnlyList<QuestionAnswer> answers)
    {
        if (ValidateRuleVersion(questionnaire, rules) is { } issue)
            return new(null, [issue]);
        if (!QuestionValues.IsText(scenario))
            return new(null, [new(QuestionnaireIssueKind.Scenario)]);

        var preview = QuestionVisibility.Evaluate(questionnaire.Fields, answers);
        if (preview.Issues.Count > 0)
            return new(null, preview.Issues);

        var fields = questionnaire.Fields.ToDictionary(field => field.Code);
        var byCode = preview.Answers.ToLookup(answer => answer.FieldCode);
        var matched = rules.Rules.OrderBy(rule => rule.Position)
            .Where(rule => byCode[rule.FieldCode].Any(answer =>
                QuestionValues.Matches(fields[rule.FieldCode], answer, rule.Operator, rule.Operand)))
            .ToArray();
        var snapshot = new UnderwritingSimulation(Guid.NewGuid(), questionnaire.ProductVersionId,
            questionnaire.QuestionnaireVersionId, rules.RuleVersionId, scenario, ResolveOutcome(matched),
            matched.Select(rule => rule.Code).ToArray(), preview.Answers);
        return new(snapshot, []);
    }

    private static SimulationOutcome ResolveOutcome(UnderwritingRule[] matched)
    {
        if (matched.Any(rule => rule.Outcome == SimulationOutcome.Decline))
            return SimulationOutcome.Decline;
        if (matched.Length == 0 || matched.Any(rule => rule.Outcome == SimulationOutcome.Refer))
            return SimulationOutcome.Refer;

        // Conflicting recommendations require human review. Keep every match in the snapshot.
        var first = matched[0].Outcome;
        return matched.All(rule => rule.Outcome == first) ? first : SimulationOutcome.Refer;
    }
}
