namespace PolicyAdmin.Repository.Models;

// Integer codes are persisted independently of display names. The service owns their meaning.
public sealed record UnderwritingLoadingRow(int Life, int Benefit, int Kind, decimal Amount);
public sealed record UnderwritingTermRow(int Life, int Benefit, int Kind, string Reason);

// Revision and DateModified are assigned by the database. RelatedRevision refers to this quote's history.
public sealed record UnderwritingActionRow(int Revision, Guid SubmissionId, int Kind, int? Life,
    int? RelatedRevision, int? Category, DateOnly? DueDate, int? Outcome, string? Reason,
    decimal? AnnualGbp, DateTimeOffset? ExpiresAt, string ChangedBy, DateTimeOffset DateModified,
    UnderwritingLoadingRow[] Loadings, string? ActorUid = null, string? AssigneeUid = null,
    UnderwritingTermRow[]? Terms = null, string? FileName = null, string? MediaType = null, byte[]? Content = null);
