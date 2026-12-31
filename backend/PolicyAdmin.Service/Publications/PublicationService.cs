using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service.Publications;

internal sealed class PublicationService(IPublicationRepository repository, IAuthorityPolicy policy,
    DemoApprovals demo) : IPublicationService
{
    private readonly PublicationWorkflow workflow = new(new ApprovalWorkflow(policy, demo));
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);

    public Task<AccessResult<PublicationItem[]>> FetchPublicationsAsync(AccessActor actor, CancellationToken token) =>
        ExecuteAsync<AccessResult<PublicationItem[]>>(actor, outcome => new(outcome), async ct =>
        {
            var state = await repository.FetchPublicationStateAsync(ct);
            var viewer = demo.Resolve(state.Access, actor.Subject);
            if (viewer is null)
                return new(AccessOutcome.Forbidden);

            return new(AccessOutcome.Allowed, state.Rows.Select(row => workflow.Describe(state, row, viewer)).ToArray());
        }, token);

    public Task<AccessOutcome> SubmitPublicationAsync(AccessActor actor, PublicationSubmission submission,
        CancellationToken token) =>
        ExecuteAsync(actor, outcome => outcome, ct => repository.ChangePublicationAsync(
            state => workflow.Submit(state, actor.Subject, submission), ct), token);

    public Task<AccessOutcome> ChangePublicationAsync(AccessActor actor, Guid id, string action,
        PublicationChange change, CancellationToken token) =>
        ExecuteAsync(actor, outcome => outcome, ct => repository.ChangePublicationAsync(
            state => workflow.Change(state, actor.Subject, id, action, change), ct), token);

    private async Task<T> ExecuteAsync<T>(AccessActor actor, Func<AccessOutcome, T> failure,
        Func<CancellationToken, Task<T>> operation, CancellationToken token)
    {
        var profile = actor.Profile;
        if (!demo.People.ContainsKey(actor.Subject) || profile.BrokerageId is not null ||
            !profile.Permissions.Contains(DemoApprovals.Fetch) || !AccessPolicy.ConsistentScope(profile.Roles, null))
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
