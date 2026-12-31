using System.IO.Compression;
using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.VisualBasic.FileIO;

namespace PolicyAdmin.Service.Rates;

internal sealed record RateRow(long Number, string[] Fields);

internal static class RateFileReader
{
    internal static readonly string[] Columns =
        ["Cover", "Age", "Smoker", "SecondAge", "SecondSmoker", "TermYears", "BenefitCode", "CoverBand", "AnnualRate"];

    public static IEnumerable<RateRow> ReadRows(Stream source, RateFileFormat format, RateImportLimits limits) => format switch
    {
        RateFileFormat.Csv => ReadCsvRows(source),
        RateFileFormat.Xlsx => ReadExcelRows(source, limits),
        _ => throw new InvalidDataException()
    };

    private static IEnumerable<RateRow> ReadCsvRows(Stream source)
    {
        using var parser = new TextFieldParser(source, new UTF8Encoding(false, true), true, leaveOpen: true);
        parser.SetDelimiters(",");
        while (!parser.EndOfData)
        {
            var line = parser.LineNumber;
            if (parser.ReadFields() is { } fields)
                yield return new RateRow(line, fields);
        }
    }

    private static string ReadCell(IXLCell cell)
    {
        if (cell.DataType != XLDataType.Number)
            return cell.Value.ToString(CultureInfo.InvariantCulture).Trim();

        // Excel stores numbers as doubles. Convert scientific notation without rounding an input to zero.
        var number = cell.GetDouble();
        var text = number.ToString("R", CultureInfo.InvariantCulture);
        if (!decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
            (double)value != number)
            throw new InvalidDataException();

        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static IEnumerable<RateRow> ReadExcelRows(Stream source, RateImportLimits limits)
    {
        using (var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true))
        {
            long remaining = limits.MaxWorkbookBytes;
            foreach (var entry in archive.Entries)
            {
                if (entry.Length > remaining)
                    throw new InvalidDataException();
                remaining -= entry.Length;
            }
        }
        source.Position = 0;
        using var workbook = new XLWorkbook(source);
        if (workbook.Worksheets.Count != 1)
            throw new InvalidDataException();

        foreach (var row in workbook.Worksheets.Single().RowsUsed())
        {
            if (row.CellsUsed().Any(cell => cell.HasFormula || cell.Address.ColumnNumber > Columns.Length))
                throw new InvalidDataException();

            var fields = row.Cells(1, Columns.Length)
                .Select(ReadCell).ToArray();
            yield return new RateRow(row.RowNumber(), fields);
        }
    }
}
