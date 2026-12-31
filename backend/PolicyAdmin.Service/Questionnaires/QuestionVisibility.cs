using System.Globalization;

namespace PolicyAdmin.Service.Questionnaires;

internal static class QuestionVisibility
{
    // Technical work budget for a preview. Never expand an unrestricted count supplied by a client.
    internal const int MaxExpandedFields = 10_000;
    private const int Root = 0;

    internal static QuestionnairePreview Evaluate(IReadOnlyList<QuestionField> fields,
        IReadOnlyList<QuestionAnswer> answers)
    {
        var byCode = fields.ToDictionary(field => field.Code);
        Dictionary<VisibleQuestion, QuestionAnswer> supplied = [];
        if (answers is null)
            return new([], [], [new(QuestionnaireIssueKind.InvalidAnswer)]);

        foreach (var answer in answers)
        {
            if (answer is null || !QuestionValues.IsCode(answer.FieldCode) ||
                !byCode.TryGetValue(answer.FieldCode, out var field) ||
                (field.ParentCode is null ? answer.Occurrence != Root : answer.Occurrence <= Root) ||
                !supplied.TryAdd(new(answer.FieldCode, answer.Occurrence), answer))
                return new([], [], [new(QuestionnaireIssueKind.InvalidAnswer, answer?.FieldCode, answer?.Occurrence)]);
        }

        List<VisibleQuestion> visible = [];
        List<QuestionnaireIssue> errors = [];
        Dictionary<VisibleQuestion, QuestionAnswer> accepted = [];
        Dictionary<string, int> repeats = [];
        var remaining = MaxExpandedFields;
        foreach (var field in fields.OrderBy(field => field.Position))
        {
            var parent = field.ParentCode;
            var count = parent is null ? 1 : repeats.GetValueOrDefault(parent);
            if (count > remaining)
                return new([], [], [new(QuestionnaireIssueKind.ExpansionLimit, field.Code)]);

            remaining -= count;
            for (var index = 0; index < count; index++)
            {
                var occurrence = parent is null ? Root : index + 1;
                if (!IsVisible(field, occurrence, byCode, accepted))
                    continue;

                var key = new VisibleQuestion(field.Code, occurrence);
                visible.Add(key);
                if (field.Kind == QuestionKind.RepeatableGroup)
                    repeats[field.Code] = 0;
                if (!supplied.TryGetValue(key, out var answer) || answer.Values is { Count: 0 })
                {
                    if (field.Required)
                        errors.Add(new(QuestionnaireIssueKind.Required, field.Code, occurrence));
                    continue;
                }

                if (!QuestionValues.ValidAnswer(field, answer.Values))
                {
                    errors.Add(new(QuestionnaireIssueKind.InvalidAnswer, field.Code, occurrence));
                    continue;
                }

                if (field.Kind == QuestionKind.RepeatableGroup)
                {
                    var size = int.Parse(answer.Values[0], CultureInfo.InvariantCulture);
                    if (field.Required && size == 0)
                    {
                        errors.Add(new(QuestionnaireIssueKind.Required, field.Code, occurrence));
                        continue;
                    }
                    repeats[field.Code] = size;
                }
                accepted.Add(key, answer with { Values = answer.Values.ToArray() });
            }
        }

        // Hidden answers are intentionally excluded from conditions, simulations and the retained snapshot.
        foreach (var item in supplied.Keys)
        {
            var parent = byCode[item.FieldCode].ParentCode;
            if (parent != null && repeats.TryGetValue(parent, out var count) && item.Occurrence > count)
                errors.Add(new(QuestionnaireIssueKind.InvalidAnswer, item.FieldCode, item.Occurrence));
        }
        return new(visible, accepted.Values.ToArray(), errors);
    }

    private static bool IsVisible(QuestionField field, int occurrence, Dictionary<string, QuestionField> byCode,
        Dictionary<VisibleQuestion, QuestionAnswer> accepted)
    {
        if (field.VisibleWhenCode is null)
            return true;

        var source = byCode[field.VisibleWhenCode];
        var key = new VisibleQuestion(source.Code, source.ParentCode is null ? Root : occurrence);
        return accepted.TryGetValue(key, out var answer) &&
            QuestionValues.Matches(source, answer, RuleOperator.Equal, field.VisibleWhenValue!);
    }
}
