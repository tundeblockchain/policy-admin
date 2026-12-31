using System.Globalization;
using System.Numerics;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Publications;

public sealed record RateReviewPage(int Page, int PageSize, long TotalCount, Guid RateVersionId,
    Guid? PreviousRateVersionId, RateComparison[] Items);

public sealed record RateComparison(int FirstAge, bool FirstSmoker, int? SecondAge, bool? SecondSmoker,
    int TermYears, string BenefitCode, string CoverBand, string AnnualRate, string? PreviousRate, string? PercentageChange)
{
    // Preserve the full scale of System.Decimal when converting rates to invariant JSON or CSV strings.
    private const int DecimalScale = 28;
    private const int PercentageScale = 2;
    private const int PercentPerUnit = 100;
    private static readonly string RateFormat = "0." + new string('#', DecimalScale);
    private static readonly BigInteger DisplayFactor = BigInteger.Pow(10, PercentageScale);

    internal static RateComparison FromRow(PublicationRate row) =>
        new(row.FirstAge, row.FirstSmoker, row.SecondAge, row.SecondSmoker, row.TermYears,
            row.BenefitCode, row.CoverBand, row.AnnualRate.ToString(RateFormat, CultureInfo.InvariantCulture),
            row.PreviousRate?.ToString(RateFormat, CultureInfo.InvariantCulture),
            CalculatePercentageChange(row.AnnualRate, row.PreviousRate));

    internal static string? CalculatePercentageChange(decimal current, decimal? previous)
    {
        if (previous is null or 0)
            return null;

        // Scale both inputs to integers before division. Even two valid decimal rates can overflow a
        // decimal ratio. Round once to nearest even for display, leaving both underlying rates unchanged.
        var baseline = ScaleRate(previous.Value);
        var numerator = (ScaleRate(current) - baseline) * PercentPerUnit * DisplayFactor;
        var units = BigInteger.DivRem(BigInteger.Abs(numerator), baseline, out var remainder);
        var midpoint = (remainder * 2).CompareTo(baseline);
        if (midpoint > 0 || (midpoint == 0 && !units.IsEven))
            units++;

        var whole = BigInteger.DivRem(units, DisplayFactor, out var fraction);
        var sign = numerator.Sign < 0 && !units.IsZero ? "-" : "";
        return sign + whole.ToString(CultureInfo.InvariantCulture) + "." +
            fraction.ToString(CultureInfo.InvariantCulture).PadLeft(PercentageScale, '0');
    }

    private static BigInteger ScaleRate(decimal rate)
    {
        var text = rate.ToString("F" + DecimalScale, CultureInfo.InvariantCulture);
        return BigInteger.Parse(text.Replace(".", ""), CultureInfo.InvariantCulture);
    }
}
