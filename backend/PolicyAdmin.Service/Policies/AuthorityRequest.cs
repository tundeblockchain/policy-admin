namespace PolicyAdmin.Service.Policies;

public enum ApprovalTransaction
{
    UnderwritingDecision = 1,
    UnderwritingOverride,
    ClaimDecision,
    ClaimPayment,
    ProductPublication,
    RateChange,
    LargeRefund,
    BackdatedPolicyChange
}

public enum AuthorityOutcome { Denied, Escalate, AwaitingApproval, Permitted }

// Resolve these grants from the current verified principal across all roles.
public sealed record AuthorityActor(
    string Subject,
    bool IsHuman,
    IReadOnlySet<ApprovalTransaction> MaySubmit,
    IReadOnlySet<ApprovalTransaction> MayApprove,
    decimal? UnderwritingLimit,
    decimal? ClaimsLimit);

// Use the server's assessed exposure and recorded maker for the exact change under review.
public sealed record AuthorityRequest(ApprovalTransaction Transaction, string MakerSubject, decimal? AssessedAmount);
