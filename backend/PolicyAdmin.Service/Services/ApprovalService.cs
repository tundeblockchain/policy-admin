using System.Data;
using System.Data.Common;
using System.Globalization;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Services;

internal sealed class ApprovalService(IApprovalRepository repository, IAuthorityPolicy policy, DemoApprovals demo)
    : IApprovalService
{
    public Task<AccessResult<ApprovalItem[]>> ListAsync(AccessActor actor, CancellationToken token) =>
        Execute<AccessResult<ApprovalItem[]>>(actor, DemoApprovals.Fetch, outcome => new(outcome), async ct =>
        {
            var state = await repository.ReadAsync(ct);
            var viewer = demo.Resolve(state.Access, actor.Subject);
            if (viewer is null)
                return new(AccessOutcome.Forbidden);

            return new(AccessOutcome.Allowed, state.Rows.Select(row => new ApprovalItem(row.Id, row.Transaction,
                row.Description, row.Amount, row.Status, row.Maker, row.Checker,
                row.Status == "Pending" && Check(row, viewer) == AuthorityOutcome.Permitted)).ToArray());
        }, token);

    public Task<AccessOutcome> SubmitAsync(AccessActor actor, ApprovalInput input, CancellationToken token) =>
        Execute(actor, DemoApprovals.Submit, outcome => outcome, ct =>
        {
            if (!Enum.TryParse<ApprovalTransaction>(input.Transaction, out var action) ||
                !Enum.IsDefined(action) || action.ToString() != input.Transaction ||
                string.IsNullOrWhiteSpace(input.Description) || input.Description.Length > 500 ||
                input.Description.Any(char.IsControl) ||
                (input.Amount is decimal amount && (!ValidAmount(amount))) ||
                (input.Amount is null && action is ApprovalTransaction.UnderwritingDecision or
                    ApprovalTransaction.UnderwritingOverride or ApprovalTransaction.ClaimPayment or
                    ApprovalTransaction.ClaimDecision or ApprovalTransaction.LargeRefund))
                return Task.FromResult(AccessOutcome.Invalid);

            var id = Guid.NewGuid();
            return repository.ChangeAsync(id, state =>
            {
                var maker = demo.Resolve(state.Access, actor.Subject);
                if (maker is null)
                    return new(AccessOutcome.Forbidden);

                var request = new AuthorityRequest(action, maker.Subject, input.Amount);
                var outcome = policy.Submit(request, maker, demo.RequiresApproval);
                if (outcome != AuthorityOutcome.AwaitingApproval)
                    return new(AccessOutcome.Forbidden);

                // Only independent review requests belong in this queue. No transaction is executed.
                var username = state.Access.Users.Single(user => user.Uid == maker.Subject).Username;
                return new(AccessOutcome.Allowed, new(id, input.Transaction, input.Description.Trim(),
                    input.Amount, "Pending", null, maker.Subject, username));
            }, ct);
        }, token);

    public Task<AccessOutcome> ReviewAsync(AccessActor actor, Guid id, CancellationToken token) =>
        Execute(actor, DemoApprovals.Approve, outcome => outcome, ct => repository.ChangeAsync(id, state =>
        {
            var checker = demo.Resolve(state.Access, actor.Subject);
            if (checker is null || checker.MayApprove.Count == 0)
                return new(AccessOutcome.Forbidden);

            var row = state.Rows.SingleOrDefault();
            if (row is null)
                return new(AccessOutcome.Missing);
            if (row.Status != "Pending")
                return new(AccessOutcome.Conflict);

            var outcome = Check(row, checker);
            if (outcome != AuthorityOutcome.Permitted)
                return new(outcome == AuthorityOutcome.Escalate ? AccessOutcome.Conflict : AccessOutcome.Forbidden);

            var username = state.Access.Users.Single(user => user.Uid == checker.Subject).Username;
            return new(AccessOutcome.Allowed, new(row.Id, row.Transaction, row.Description, row.Amount,
                "Approved", row.Revision, checker.Subject, username));
        }, ct), token);

    private static bool ValidAmount(decimal amount) =>
        amount > 0 && amount <= 90071992547409.91m && decimal.Round(amount, 2) == amount &&
        ((double)amount).ToString("F2", CultureInfo.InvariantCulture) ==
        amount.ToString("F2", CultureInfo.InvariantCulture) &&
        // The shortest browser number representation must also preserve the submitted pennies.
        decimal.Parse(((double)amount).ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) == amount;

    private AuthorityOutcome Check(ApprovalRow row, AuthorityActor checker) =>
        Enum.TryParse<ApprovalTransaction>(row.Transaction, out var action) && action.ToString() == row.Transaction
            ? policy.Review(new(action, row.MakerUid, row.Amount), checker)
            : AuthorityOutcome.Denied;

    private async Task<T> Execute<T>(AccessActor actor, string permission, Func<AccessOutcome, T> failure,
        Func<CancellationToken, Task<T>> operation, CancellationToken token)
    {
        if (!demo.People.ContainsKey(actor.Subject) || actor.Profile.BrokerageId is not null || !actor.Profile.Permissions.Contains(permission) ||
            !actor.Profile.Permissions.Contains(DemoApprovals.Fetch))
            return failure(AccessOutcome.Forbidden);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(8));
        try
        {
            return await operation(deadline.Token);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return failure(AccessOutcome.Unavailable);
        }
        catch (Exception error) when (error is DbException or DataException or TimeoutException)
        {
            return failure(AccessOutcome.Unavailable);
        }
    }
}
