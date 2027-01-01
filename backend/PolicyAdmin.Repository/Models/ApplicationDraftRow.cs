namespace PolicyAdmin.Repository.Models;

public sealed record ApplicationDraftRow(Guid QuoteId, string ApplicationReference, Guid QuestionnaireVersionId,
    DateTimeOffset ExpiresAt, string ChangedBy, DateTimeOffset DateModified);
