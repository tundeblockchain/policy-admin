using System.Globalization;
using System.Text;
using PolicyAdmin.Service.Publications;

namespace PolicyAdmin.Api.Controllers;

internal static class RateReviewCsv
{
    private const string Header = "FirstAge,FirstSmoker,SecondAge,SecondSmoker,TermYears,BenefitCode," +
        "CoverBand,AnnualRate,PreviousRate,PercentageChange";
    private const int BufferCharacters = 16 * 1024;

    internal static async Task WriteAsync(Stream output, IAsyncEnumerable<RateComparison> rows, CancellationToken token)
    {
        await using var writer = new StreamWriter(output, new UTF8Encoding(true), BufferCharacters, leaveOpen: true)
        {
            NewLine = "\r\n"
        };
        await writer.WriteLineAsync(Header.AsMemory(), token);
        await foreach (var row in rows.WithCancellation(token))
        {
            var line = string.Join(',', row.FirstAge.ToString(CultureInfo.InvariantCulture), BooleanText(row.FirstSmoker),
                row.SecondAge?.ToString(CultureInfo.InvariantCulture), BooleanText(row.SecondSmoker),
                row.TermYears.ToString(CultureInfo.InvariantCulture), QuoteCode(row.BenefitCode),
                QuoteCode(row.CoverBand), row.AnnualRate, row.PreviousRate, row.PercentageChange);
            await writer.WriteLineAsync(line.AsMemory(), token);
        }
        await writer.FlushAsync(token);
    }

    private static string BooleanText(bool? value) => value switch { true => "true", false => "false", _ => "" };

    private static string QuoteCode(string value)
    {
        // Quoting alone cannot prevent spreadsheet formula evaluation. Only these two fields are free text.
        var index = 0;
        while (index < value.Length && (char.IsWhiteSpace(value[index]) || char.IsControl(value[index]) ||
            char.GetUnicodeCategory(value[index]) == UnicodeCategory.Format))
            index++;
        if (index > 0 || value is [('=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠'), ..])
            value = "'" + value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
