using System.Globalization;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Questionnaires;

internal static class QuestionValues
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private const NumberStyles NumericStyle = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    // Indexed codes can repeat on every expanded field and validation issue.
    internal const int MaximumCodeBytes = 128;
    internal static bool IsText(string? value) =>
        value is not null && !value.Contains('\0') &&
        value.Any(character => !char.IsWhiteSpace(character) && character != '\uFEFF');

    internal static bool IsCode(string? value) => value is not null && IsText(value) &&
        value == value.Trim() && System.Text.Encoding.UTF8.GetByteCount(value) <= MaximumCodeBytes;

    internal static bool ValidAnswer(QuestionField field, IReadOnlyList<string> values)
    {
        if (values is not { Count: > 0 } ||
            (values.Count > 1 && field.Kind is not (QuestionKind.MultipleChoice or QuestionKind.Attachment)) ||
            !values.All(value => ValidValue(field, value)))
            return false;

        return field.Kind == QuestionKind.Attachment
            ? values.Select(Guid.Parse).Distinct().Count() == values.Count
            : values.Distinct(StringComparer.Ordinal).Count() == values.Count;
    }

    internal static bool ValidValue(QuestionField field, string value) =>
        IsText(value) && field.Kind switch
        {
            QuestionKind.YesNo => value is "Yes" or "No",
            QuestionKind.SingleChoice or QuestionKind.MultipleChoice => field.Options.Contains(value),
            QuestionKind.Text => true,
            QuestionKind.Number => TryParseExact(value, out _),
            QuestionKind.Currency => TryParseExact(value, out var amount) && GbpPrecision.IsRepresentable(amount),
            QuestionKind.Date => DateOnly.TryParseExact(value, "yyyy-MM-dd", Invariant, DateTimeStyles.None, out _),
            QuestionKind.Attachment => Guid.TryParseExact(value, "D", out var id) && id != Guid.Empty,
            QuestionKind.RepeatableGroup => int.TryParse(value, NumberStyles.None, Invariant, out _),
            _ => false
        };

    // Decimal.TryParse can round long fractional input. Require exact values before comparing a threshold.
    private static bool TryParseExact(string value, out decimal number)
    {
        if (!decimal.TryParse(value, NumericStyle, Invariant, out number))
            return false;

        static string Normalize(string text)
        {
            var digits = text.TrimStart('+', '-').TrimStart('0');
            if (digits.Contains('.'))
                digits = digits.TrimEnd('0').TrimEnd('.');
            return digits;
        }

        return Normalize(value) == Normalize(number.ToString(Invariant));
    }

    internal static bool Matches(QuestionField field, QuestionAnswer answer, RuleOperator op, string operand)
    {
        // Both the operand and answer were validated against the same field before comparison.
        if (field.Kind is QuestionKind.MultipleChoice or QuestionKind.SingleChoice or QuestionKind.Text or QuestionKind.YesNo)
            return op == RuleOperator.Equal && answer.Values.Contains(operand);
        if (field.Kind == QuestionKind.Attachment)
            return op == RuleOperator.Equal && answer.Values.Any(value => Guid.Parse(value) == Guid.Parse(operand));

        var first = answer.Values[0];
        var comparison = field.Kind == QuestionKind.Date
            ? string.CompareOrdinal(first, operand)
            : decimal.Parse(first, NumericStyle, Invariant).CompareTo(decimal.Parse(operand, NumericStyle, Invariant));

        return op switch
        {
            RuleOperator.Equal => comparison == 0,
            RuleOperator.LessThan => comparison < 0,
            RuleOperator.LessThanOrEqual => comparison <= 0,
            RuleOperator.GreaterThan => comparison > 0,
            RuleOperator.GreaterThanOrEqual => comparison >= 0,
            _ => false
        };
    }
}
