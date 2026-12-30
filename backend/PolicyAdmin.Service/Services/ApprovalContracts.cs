namespace PolicyAdmin.Service.Services;

public sealed record ApprovalInput(string Transaction, string Description, decimal? Amount);
public sealed record ApprovalItem(Guid Id, string Transaction, string Description, decimal? Amount,
    string Status, string Maker, string? Checker, bool CanApprove);
