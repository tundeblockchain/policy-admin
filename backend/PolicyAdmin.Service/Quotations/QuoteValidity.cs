namespace PolicyAdmin.Service.Quotations;

internal sealed record QuoteValidity(bool RequiresRepricing, bool EligibleForConversion)
{
    public const int DefaultValidityDays = 30;

    // Calculate once when pricing a revision. Changing the configured duration must not reset existing holds.
    public static DateTimeOffset CalculateExpiry(DateTimeOffset pricedAt, int validityDays = DefaultValidityDays)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(validityDays);
        // PostgreSQL timestamps store microseconds. Return the same instant before and after persistence.
        var expiry = pricedAt.ToUniversalTime().AddDays(validityDays);
        return expiry.AddTicks(-(expiry.Ticks % TimeSpan.TicksPerMicrosecond));
    }

    // The first instant outside the hold is the expiry itself. Use the server's saved inputs and acceptance.
    public static QuoteValidity EvaluateRevision(DateTimeOffset expiresAt, DateTimeOffset now,
        bool inputsUnchanged, bool isFull, bool isAccepted)
    {
        var retainPricing = inputsUnchanged && now < expiresAt;
        return new(!retainPricing, retainPricing && isFull && isAccepted);
    }
}
