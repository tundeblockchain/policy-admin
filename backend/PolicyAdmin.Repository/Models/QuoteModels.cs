namespace PolicyAdmin.Repository.Models;

internal sealed record CoverBandRow(Guid ProductVersionId, decimal[] UpperLimits);

public sealed record QuoteRow(Guid QuoteId, string Reference, Guid ProductVersionId, Guid RateVersionId,
    Guid FormulaVersionId, string? BrokerageId, string AssignedSubject, string? FirstCustomerReference,
    string? SecondCustomerReference, DateOnly ProposedStartDate, DateOnly FirstBirthDate, bool FirstSmoker,
    DateOnly? SecondBirthDate, bool? SecondSmoker, int TermYears, string Frequency,
    decimal PolicyMinimumAdjustmentGbp, decimal AnnualGbp, decimal RegularInstalmentGbp,
    decimal LastInstalmentGbp, string ChangedBy)
{
    // Npgsql uses parameterless constructors when reading nested PostgreSQL composite values.
    private QuoteRow() : this(default, null!, default, default, default, null, null!, null, null, default,
        default, false, null, null, default, null!, default, default, default, default, null!) { }
}

public sealed record StoredQuote(QuoteRow Quote, CoverRow[] Covers, BreakdownRow[] Benefits,
    DateTimeOffset PricedAt, DateTimeOffset? ExpiresAt, Guid? ParentId, int? Relation, QuoteActionRow[] Actions)
{
    // Npgsql binds the composite's integer field. Older quotes have no relation metadata.
    public QuoteRelation? ReadRelation() => Relation is null ? null :
        Enum.IsDefined((QuoteRelation)Relation.Value) ? (QuoteRelation)Relation.Value :
        throw new System.Data.DataException("Unknown quote relationship.");

    private StoredQuote() : this(null!, [], [], default, null, null, null, []) { }
}

public sealed record QuoteActionRow(Guid QuoteId, int Action, string? ApplicationReference,
    DateTimeOffset DateModified, string ChangedBy)
{
    public QuoteStatus ReadAction() => (QuoteStatus)Action is QuoteStatus.Accepted or QuoteStatus.Converted
        ? (QuoteStatus)Action : throw new System.Data.DataException("Unknown quote action.");

    private QuoteActionRow() : this(default, default, null, default, null!) { }
}
