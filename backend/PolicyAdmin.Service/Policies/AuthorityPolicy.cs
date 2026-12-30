using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Service.Policies;

internal sealed class AuthorityPolicy : IAuthorityPolicy
{
    public AuthorityOutcome Submit(AuthorityRequest request, AuthorityActor maker,
        IReadOnlyDictionary<ApprovalTransaction, bool> requiresApproval)
    {
        if (!Valid(request) || maker.Subject != request.MakerSubject ||
            !maker.MaySubmit.Contains(request.Transaction))
            return AuthorityOutcome.Denied;

        if (request.Transaction == ApprovalTransaction.ClaimPayment)
            return AuthorityOutcome.AwaitingApproval;

        if (!requiresApproval.TryGetValue(request.Transaction, out var required))
            return AuthorityOutcome.Denied;

        return required ? AuthorityOutcome.AwaitingApproval : CheckLimit(request, maker);
    }

    // Only review a pending change. A later configuration change cannot waive its check.
    public AuthorityOutcome Review(AuthorityRequest pending, AuthorityActor checker)
    {
        if (!Valid(pending) || !ValidSubject(checker.Subject) || checker.Subject == pending.MakerSubject ||
            !checker.IsHuman || !checker.MayApprove.Contains(pending.Transaction))
            return AuthorityOutcome.Denied;

        return CheckLimit(pending, checker);
    }

    private static bool ValidSubject(string subject) =>
        !string.IsNullOrWhiteSpace(subject) && subject == subject.Trim();

    private static bool Valid(AuthorityRequest request) =>
        ValidSubject(request.MakerSubject) && Enum.IsDefined(request.Transaction) &&
        request.AssessedAmount is not < 0 &&
        (!RequiresLimit(request.Transaction) || request.AssessedAmount.HasValue);

    private static bool RequiresLimit(ApprovalTransaction transaction) =>
        transaction is ApprovalTransaction.UnderwritingDecision or ApprovalTransaction.UnderwritingOverride
            or ApprovalTransaction.ClaimDecision or ApprovalTransaction.ClaimPayment;

    private static AuthorityOutcome CheckLimit(AuthorityRequest request, AuthorityActor actor)
    {
        if (!RequiresLimit(request.Transaction))
            return AuthorityOutcome.Permitted;

        var limit = request.Transaction is ApprovalTransaction.ClaimDecision or ApprovalTransaction.ClaimPayment
            ? actor.ClaimsLimit
            : actor.UnderwritingLimit;
        if (limit is null or < 0)
            return AuthorityOutcome.Denied;

        return request.AssessedAmount <= limit ? AuthorityOutcome.Permitted : AuthorityOutcome.Escalate;
    }
}
