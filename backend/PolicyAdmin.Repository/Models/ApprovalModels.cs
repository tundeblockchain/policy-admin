namespace PolicyAdmin.Repository.Models;

public sealed record ApprovalRow(Guid Id, string Transaction, string Description, decimal? Amount,
    string Status, string MakerUid, string Maker, string? Checker, long Revision, string? Reason,
    string ChangedBy, DateTime DateModified);

public sealed record ApprovalState(AccessSnapshot Access, ApprovalRow[] Rows);

public sealed record ApprovalWrite(Guid Id, string Transaction, string Description, decimal? Amount,
    string Status, long? Revision, string ActorUid, string ActorName,
    string? Reason = null, string? CheckerUid = null, string? CheckerName = null);

public sealed record ApprovalDecision(AccessOutcome Outcome, ApprovalWrite? Write = null);
