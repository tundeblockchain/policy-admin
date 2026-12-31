using System.Globalization;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.VisualBasic.FileIO;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Rates;

namespace PolicyAdmin.Service.Services;

internal sealed class RateImportService(RateImportLimits? options = null) : IRateImportService
{
    private readonly RateImportLimits limits = options ?? new();

    public RatePreview PreviewRateImport(Stream source, RateFileFormat format, RateVersion candidate,
        RateGrid configuration, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (candidate.ProductVersionId == Guid.Empty || candidate.ProductVersionId != configuration.ProductVersionId ||
            candidate.RateVersionId == Guid.Empty || configuration.ExistingRateVersions.Contains(candidate.RateVersionId) ||
            candidate.EffectiveTo <= candidate.EffectiveFrom)
            return new(candidate, new Dictionary<RateKey, decimal>(), [new("InvalidVersion")]);

        if (configuration.RequiredRates.Count == 0)
            return new(candidate, new Dictionary<RateKey, decimal>(), [new("MissingConfiguration")]);

        Dictionary<RateKey, decimal> rates = [];
        List<RateError> errors = [];
        try
        {
            using var rows = RateFileReader.ReadRows(source, format, limits).GetEnumerator();
            if (!rows.MoveNext() || !rows.Current.Fields.SequenceEqual(RateFileReader.Columns))
                return new(candidate, rates, [new("InvalidHeader")]);

            var count = 0;
            while (rows.MoveNext())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (++count > limits.RowLimit(format))
                    return new(candidate, new Dictionary<RateKey, decimal>(), [new("TooManyRows")]);
                if (errors.Count >= limits.MaxErrors)
                    break;
                var row = rows.Current;
                if (ParseRate(row.Fields) is not { } rate)
                    errors.Add(new("InvalidRow", row.Number));
                else if (!configuration.RequiredRates.Contains(rate.Key))
                    errors.Add(new("UnexpectedRate", row.Number, rate.Key));
                else if (rate.Value == 0 && !configuration.AllowZeroRates)
                    errors.Add(new("ZeroRate", row.Number, rate.Key));
                else if (decimal.Round(rate.Value, configuration.RatePrecision) != rate.Value)
                    errors.Add(new("RatePrecision", row.Number, rate.Key));
                else if (!rates.TryAdd(rate.Key, rate.Value))
                    errors.Add(new("DuplicateRate", row.Number, rate.Key));
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or MalformedLineException or
            FileFormatException or OpenXmlPackageException or System.Xml.XmlException or System.Text.DecoderFallbackException)
        {
            return new(candidate, new Dictionary<RateKey, decimal>(), [new("InvalidFile")]);
        }

        foreach (var key in configuration.RequiredRates.Except(rates.Keys).Take(limits.MaxErrors - errors.Count))
            errors.Add(new("MissingRate", Key: key));

        if (errors.Count != 0)
            rates.Clear();

        return new(candidate, rates, errors);
    }

    private static (RateKey Key, decimal Value)? ParseRate(string[] fields)
    {
        if (fields is not [var cover, var age, var smoker, var secondAge, var secondSmoker, var term,
            var benefit, var band, var annualRate])
            return null;

        if (string.IsNullOrWhiteSpace(benefit) || string.IsNullOrWhiteSpace(band) ||
            ParseLife(age, smoker) is not { } first ||
            !int.TryParse(term, NumberStyles.None, CultureInfo.InvariantCulture, out var years) ||
            !TryParseExactRate(annualRate, out var value))
            return null;

        RateLife? second = null;
        if (cover == "Joint")
        {
            second = ParseLife(secondAge, secondSmoker);
            if (second is null)
                return null;
        }
        else if (cover != "Single" || secondAge != "" || secondSmoker != "")
            return null;

        if (second is not null && (first.Age, first.Smoker).CompareTo((second.Age, second.Smoker)) > 0)
            (first, second) = (second, first);

        return (new(first, second, years, benefit, band), value);
    }

    private static bool TryParseExactRate(string text, out decimal value)
    {
        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
            return false;

        // Decimal.TryParse can silently round digits that exceed decimal precision.
        static string Normalize(string input) =>
            (input.Contains('.') ? input.TrimEnd('0').TrimEnd('.') : input).TrimStart('0');

        return Normalize(text) == Normalize(value.ToString(CultureInfo.InvariantCulture));
    }

    private static RateLife? ParseLife(string age, string smoker)
    {
        if (!int.TryParse(age, NumberStyles.None, CultureInfo.InvariantCulture, out var years) ||
            !bool.TryParse(smoker, out var smokes))
            return null;

        return new(years, smokes);
    }
}
