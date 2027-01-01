namespace PolicyAdmin.Repository.Models;

internal sealed record CoverBandRow(Guid ProductVersionId, decimal[] UpperLimits);

public sealed record QuoteRow(Guid QuoteId, string Reference, Guid ProductVersionId, Guid RateVersionId,
    Guid FormulaVersionId, string? BrokerageId, string AssignedSubject, string? FirstCustomerReference,
    string? SecondCustomerReference, DateOnly ProposedStartDate, DateOnly FirstBirthDate, bool FirstSmoker,
    DateOnly? SecondBirthDate, bool? SecondSmoker, int TermYears, string Frequency,
    decimal PolicyMinimumAdjustmentGbp, decimal AnnualGbp, decimal RegularInstalmentGbp,
    decimal LastInstalmentGbp, string ChangedBy);
