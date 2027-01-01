using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Quotations;

// Route names stay human readable. Commands are distinct from the status produced by a transition.
public enum QuoteCommand
{
    Duplicate = 1,
    Accept = 2,
    Convert = 3,
    Reprice = 4,
    Revise = 5
}

public sealed record QuoteRevision(QuoteRequest Input, QuoteResponse Quote,
    [property: JsonConverter(typeof(JsonStringEnumConverter<QuoteStatus>))]
    QuoteStatus Status,
    DateTimeOffset ExpiresAt, string? ParentReference, string? ApplicationReference, int Revision);

public sealed record QuoteHistoryResult(AccessOutcome Outcome, QuoteRevision[]? Data = null, string? Failure = null,
    string? EligibilityMessage = null)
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

internal sealed record QuoteOrigin(DateTimeOffset ExpiresAt, QuoteRow? Parent = null, QuoteRelation Relation = QuoteRelation.Root);
