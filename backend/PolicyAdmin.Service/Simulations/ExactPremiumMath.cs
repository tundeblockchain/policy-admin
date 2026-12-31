using System.Numerics;

namespace PolicyAdmin.Service.Simulations;

internal static class ExactPremiumMath
{
    private const int DecimalPlaces = 28;
    private const int GbpDecimalPlaces = 2;
    private const decimal PencePerPound = 100m;
    private static readonly BigInteger Scale = BigInteger.Pow(10, DecimalPlaces);
    private static readonly BigInteger Penny = BigInteger.Pow(10, DecimalPlaces - GbpDecimalPlaces);

    // Scaling the decimal directly can overflow. Read its three unsigned coefficient words instead.
    private static BigInteger Units(decimal amount)
    {
        const int wordBits = 32;
        const int decimalWords = 4;
        Span<int> words = stackalloc int[decimalWords];
        decimal.GetBits(amount, words);
        BigInteger coefficient = (uint)words[2];
        coefficient = (coefficient << wordBits) + (uint)words[1];
        coefficient = (coefficient << wordBits) + (uint)words[0];
        return coefficient * BigInteger.Pow(10, DecimalPlaces - amount.Scale) * (amount < 0 ? -1 : 1);
    }

    private static decimal RequireExact(decimal result, BigInteger expected, BigInteger denominator)
    {
        if (Units(result) * denominator != expected)
            throw new OverflowException("Premium calculation lost decimal precision.");

        return result;
    }

    public static decimal Multiply(decimal left, decimal right) =>
        RequireExact(left * right, Units(left) * Units(right), Scale);

    public static decimal Divide(decimal value, decimal divisor) =>
        RequireExact(value / divisor, Units(value) * Scale, Units(divisor));

    public static decimal Add(decimal left, decimal right) =>
        RequireExact(left + right, Units(left) + Units(right), BigInteger.One);

    // Monthly division can recur. Compare the exact remainder to half a penny before rounding.
    public static decimal RoundInstalment(decimal amount, int count, MidpointRounding mode)
    {
        var divisor = Penny * count;
        var pennies = BigInteger.DivRem(Units(amount), divisor, out var remainder);
        var midpoint = (remainder * 2).CompareTo(divisor);
        if (midpoint > 0 || (midpoint == 0 && (mode == MidpointRounding.AwayFromZero || !pennies.IsEven)))
            pennies++;

        return (decimal)pennies / PencePerPound;
    }
}
