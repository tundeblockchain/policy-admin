namespace PolicyAdmin.Service.Services;

public sealed record ApprovalInput(string Transaction, string Description, decimal? Amount);

public enum ApprovalAction { Approve, Reject, Refer, Withdraw, Resubmit }

public sealed record ApprovalChange(long Revision, string? Reason = null, string? Description = null,
    decimal? Amount = null);

public sealed record ApprovalItem(Guid Id, string Transaction, string Description, decimal? Amount,
    string Status, string Maker, string? Checker, bool CanApprove, long Revision, string? Reason,
    string ChangedBy, DateTime DateModified, bool CanReject, bool CanRefer, bool CanWithdraw, bool CanResubmit);
