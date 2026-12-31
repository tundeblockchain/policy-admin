using System.Diagnostics.CodeAnalysis;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Services;

internal sealed class ApprovalWorkflow(IAuthorityPolicy policy, DemoApprovals demo)
{
    private const int MaxDescriptionLength = 500;
    private const int MaxReasonLength = 500;
    private const string Pending = "Pending", Referred = "Referred";

    public static string Permission(ApprovalAction action) =>
        action is ApprovalAction.Withdraw or ApprovalAction.Resubmit ? DemoApprovals.Submit : DemoApprovals.Approve;

    public ApprovalItem Describe(ApprovalRow row, AuthorityActor viewer)
    {
        var review = row.Status == Pending && Review(row, viewer) == AuthorityOutcome.Permitted;
        var owner = viewer.Subject == row.MakerUid && TryTransaction(row.Transaction, out var transaction)
            && viewer.MaySubmit.Contains(transaction);
        return new(row.Id, row.Transaction, row.Description, row.Amount, row.Status, row.Maker, row.Checker,
            review, row.Revision, row.Reason, row.ChangedBy, row.DateModified, review, review,
            owner && row.Status == Pending, owner && row.Status == Referred);
    }

    public ApprovalDecision Submit(ApprovalState state, Guid id, string subject, ApprovalInput input)
    {
        var maker = demo.Resolve(state.Access, subject);
        if (maker is null)
            return new(AccessOutcome.Forbidden);

        return Propose(state, maker, id, input, null, null);
    }

    public ApprovalDecision Change(ApprovalState state, string subject, ApprovalAction action, ApprovalChange change,
        bool allowReferredWithdrawal = false)
    {
        var actor = demo.Resolve(state.Access, subject);
        var user = AccessPolicy.AuthorizedActor(state.Access, subject, Permission(action));
        if (actor is null || user is null)
            return new(AccessOutcome.Forbidden);

        var row = state.Rows.SingleOrDefault();
        if (row is null)
            return new(AccessOutcome.Missing);

        var makerAction = action is ApprovalAction.Withdraw or ApprovalAction.Resubmit;
        if (makerAction != (row.MakerUid == subject))
            return new(AccessOutcome.Forbidden);

        if (!Enum.IsDefined(action) || change.Revision <= 0 || !ValidReason(change.Reason, action))
            return new(AccessOutcome.Invalid);

        var requiredStatus = action == ApprovalAction.Resubmit ? Referred : Pending;
        var referredWithdrawal = allowReferredWithdrawal && action == ApprovalAction.Withdraw && row.Status == Referred;
        if (row.Revision != change.Revision || (row.Status != requiredStatus && !referredWithdrawal))
            return new(AccessOutcome.Conflict);

        var reason = IsBlank(change.Reason) ? null : change.Reason.Trim();
        if (action == ApprovalAction.Resubmit)
        {
            var input = new ApprovalInput(row.Transaction, change.Description ?? string.Empty, change.Amount);
            return Propose(state, actor, row.Id, input, row.Revision, reason);
        }

        if (change.Description is not null || change.Amount is not null)
            return new(AccessOutcome.Invalid);

        if (!makerAction)
        {
            var result = Review(row, actor);
            if (result != AuthorityOutcome.Permitted)
                return new(result == AuthorityOutcome.Escalate ? AccessOutcome.Conflict : AccessOutcome.Forbidden);
        }

        var status = action switch
        {
            ApprovalAction.Approve => "Approved",
            ApprovalAction.Reject => "Rejected",
            ApprovalAction.Refer => Referred,
            ApprovalAction.Withdraw => "Withdrawn",
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };

        return new(AccessOutcome.Allowed, new(row.Id, row.Transaction, row.Description, row.Amount, status,
            row.Revision, subject, user.Username, reason, makerAction ? null : subject, makerAction ? null : user.Username));
    }

    private ApprovalDecision Propose(ApprovalState state, AuthorityActor maker, Guid id, ApprovalInput input,
        long? revision, string? reason)
    {
        if (!TryTransaction(input.Transaction, out var transaction) ||
            IsBlank(input.Description) || input.Description.Length > MaxDescriptionLength ||
            input.Description.Any(char.IsControl) ||
            (input.Amount is decimal amount && (amount <= 0 || amount > demo.MaximumAmount ||
                !GbpPrecision.IsRepresentable(amount))) ||
            (input.Amount is null && transaction is ApprovalTransaction.UnderwritingDecision or
                ApprovalTransaction.UnderwritingOverride or ApprovalTransaction.ClaimPayment or
                ApprovalTransaction.ClaimDecision or ApprovalTransaction.LargeRefund))
            return new(AccessOutcome.Invalid);

        var request = new AuthorityRequest(transaction, maker.Subject, input.Amount);
        if (policy.Submit(request, maker, demo.RequiresApproval) != AuthorityOutcome.AwaitingApproval)
            return new(AccessOutcome.Forbidden);

        var username = state.Access.Users.Single(user => user.Uid == maker.Subject).Username;
        return new(AccessOutcome.Allowed, new(id, input.Transaction, input.Description.Trim(),
            input.Amount, Pending, revision, maker.Subject, username, reason));
    }

    private AuthorityOutcome Review(ApprovalRow row, AuthorityActor checker)
    {
        if (row.Amount > demo.MaximumAmount)
            return AuthorityOutcome.Escalate;

        return TryTransaction(row.Transaction, out var transaction)
            ? policy.Review(new(transaction, row.MakerUid, row.Amount), checker)
            : AuthorityOutcome.Denied;
    }

    private static bool TryTransaction(string name, out ApprovalTransaction transaction) =>
        Enum.TryParse(name, out transaction) && Enum.IsDefined(transaction) && transaction.ToString() == name;

    // JavaScript trim also treats the byte order mark as whitespace.
    private static bool IsBlank([NotNullWhen(false)] string? value) =>
        value is null || value.All(c => char.IsWhiteSpace(c) || c == '\uFEFF');

    private static bool ValidReason(string? reason, ApprovalAction action) =>
        (action != ApprovalAction.Reject || !IsBlank(reason)) &&
        (reason is null || reason.Length <= MaxReasonLength && !reason.Any(char.IsControl));
}
