using System.Globalization;

namespace PolicyAdmin.Service.Policies;

public static class GbpPrecision
{
    private const int DecimalPlaces = 2;
    private const int PencePerPound = 100;
    // JavaScript Number.MAX_SAFE_INTEGER expressed in pennies.
    private const long MaxSafePence = (1L << 53) - 1;

    public static bool IsRepresentable(decimal amount)
    {
        if (amount < 0 || amount > (decimal)MaxSafePence / PencePerPound ||
            decimal.Round(amount, DecimalPlaces) != amount)
            return false;

        var culture = CultureInfo.InvariantCulture;
        var browserValue = (double)amount;
        var format = $"F{DecimalPlaces}";
        // Both the displayed amount and the shortest JSON number must preserve the pennies.
        return browserValue.ToString(format, culture) == amount.ToString(format, culture) &&
            decimal.TryParse(browserValue.ToString("R", culture), NumberStyles.Float, culture, out var parsed) &&
            parsed == amount;
    }
}
