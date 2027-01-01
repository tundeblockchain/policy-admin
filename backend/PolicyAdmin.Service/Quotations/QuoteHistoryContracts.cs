using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Quotations;

public sealed record QuoteRevision(QuoteRequest Input, QuoteResponse Quote, string Status,
    DateTimeOffset ExpiresAt, string? ParentReference, string? ApplicationReference, int Revision);

public sealed record QuoteHistoryResult(AccessOutcome Outcome, QuoteRevision[]? Data = null, string? Failure = null)
{
    internal static QuoteHistoryResult Invalid(string failure) => new(AccessOutcome.Invalid, Failure: failure);
}

public sealed class QuoteSettings
{
    public int ValidityDays { get; init; } = QuoteValidity.DefaultValidityDays;

    public void Validate(DateTimeOffset now)
    {
        // Reject a duration which cannot be represented as a UTC expiry.
        _ = QuoteValidity.CalculateExpiry(now, ValidityDays);
    }
}

internal sealed record QuoteOrigin(DateTimeOffset ExpiresAt, QuoteRow? Parent = null, string Relation = "Root");
