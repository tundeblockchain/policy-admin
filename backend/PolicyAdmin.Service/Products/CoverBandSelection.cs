using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Products;

internal static class CoverBandSelection
{
    public static bool ValidLimits(string[] bands, decimal[]? limits)
    {
        // The final band covers the remainder up to the benefit's own maximum.
        if (limits is null || limits.Length != bands.Length - 1)
            return false;

        decimal previous = 0;
        foreach (var limit in limits)
        {
            if (!GbpPrecision.IsRepresentable(limit) || limit <= previous)
                return false;
            previous = limit;
        }
        return true;
    }

    public static string SelectBand(string[] bands, decimal[] limits, decimal amount)
    {
        // An amount exactly on a threshold stays in the lower band.
        var index = Array.BinarySearch(limits, amount);
        return bands[index < 0 ? ~index : index];
    }
}
