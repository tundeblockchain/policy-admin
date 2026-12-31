using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Services;

internal sealed class ApprovalService(IApprovalRepository repository, IAuthorityPolicy policy, DemoApprovals demo)
    : IApprovalService
{
    private readonly ApprovalWorkflow workflow = new(policy, demo);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);
    public decimal MaximumAmount => demo.MaximumAmount;

    public Task<AccessResult<ApprovalItem[]>> ListAsync(AccessActor actor, CancellationToken token) =>
        Execute<AccessResult<ApprovalItem[]>>(actor, DemoApprovals.Fetch, outcome => new(outcome), async ct =>
        {
            var state = await repository.ReadAsync(ct);
            var viewer = demo.Resolve(state.Access, actor.Subject);
            if (viewer is null)
                return new(AccessOutcome.Forbidden);

            return new(AccessOutcome.Allowed, state.Rows.Select(row => workflow.Describe(row, viewer)).ToArray());
        }, token);

    public Task<AccessOutcome> SubmitAsync(AccessActor actor, ApprovalInput input, CancellationToken token) =>
        Execute(actor, DemoApprovals.Submit, outcome => outcome, ct =>
        {
            if (input.Transaction is nameof(ApprovalTransaction.ProductPublication) or nameof(ApprovalTransaction.RateChange))
                return Task.FromResult(AccessOutcome.Invalid);

            var id = Guid.NewGuid();
            return repository.ChangeAsync(id, state => workflow.Submit(state, id, actor.Subject, input), ct);
        }, token);

    public Task<AccessOutcome> ChangeAsync(AccessActor actor, Guid id, ApprovalAction action, ApprovalChange change,
        CancellationToken token) =>
        Execute(actor, ApprovalWorkflow.Permission(action), outcome => outcome,
            ct => repository.ChangeAsync(id, state => workflow.Change(state, actor.Subject, action, change), ct), token);

    private async Task<T> Execute<T>(AccessActor actor, string permission, Func<AccessOutcome, T> failure,
        Func<CancellationToken, Task<T>> operation, CancellationToken token)
    {
        if (!demo.People.ContainsKey(actor.Subject) || actor.Profile.BrokerageId is not null || !actor.Profile.Permissions.Contains(permission) ||
            !actor.Profile.Permissions.Contains(DemoApprovals.Fetch))
            return failure(AccessOutcome.Forbidden);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(RequestTimeout);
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
