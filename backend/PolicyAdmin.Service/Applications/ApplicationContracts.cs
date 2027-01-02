namespace PolicyAdmin.Service.Applications;

public sealed record ApplicationSummary(string ApplicationReference, string QuoteReference,
    DateTimeOffset ExpiresAt, DateOnly ProposedStartDate, int TermYears, decimal LifeCoverGbp,
    decimal AnnualGbp, string Frequency, string[] CustomerReferences);

public sealed class ApplicationSettings
{
    private const int DefaultValidityDays = 90;
    private const int DefaultOfferValidityDays = 30;
    public int OfferValidityDays { get; init; } = DefaultOfferValidityDays;
    public int ValidityDays { get; init; } = DefaultValidityDays;
    public bool AutomaticDecline { get; init; }

    public void Validate(DateTimeOffset now)
    {
        _ = CalculateExpiry(now);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(OfferValidityDays);
        _ = now.AddDays(OfferValidityDays);
    }

    internal DateTimeOffset CalculateExpiry(DateTimeOffset openedAt)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ValidityDays);
        var expiry = openedAt.ToUniversalTime().AddDays(ValidityDays);
        // Match PostgreSQL precision so repeated requests see exactly the same instant.
        return expiry.AddTicks(-(expiry.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
