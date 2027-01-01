using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service.Publications;

internal sealed class FormulaPublicationService(IPublicationRepository repository,
    IAuthorityPolicy policy, DemoApprovals demo) : IFormulaPublicationService
{
    private readonly FormulaPublicationWorkflow workflow = new(new ApprovalWorkflow(policy, demo));
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);

    public Task<AccessResult<FormulaPublicationItem[]>> FetchPublicationsAsync(AccessActor actor,
        CancellationToken token) => ExecuteAsync<AccessResult<FormulaPublicationItem[]>>(actor,
        outcome => new(outcome), async ct =>
        {
            var state = await repository.FetchPublicationStateAsync(ct);
            var viewer = ResolveViewer(state.Access, actor.Subject);
            if (viewer is null)
                return new(AccessOutcome.Forbidden);

            return new(AccessOutcome.Allowed, state.FormulaRows.Select(row => workflow.Describe(state, row, viewer)).ToArray());
        }, token);

    public Task<AccessResult<Guid[]>> FetchSimulationEvidenceAsync(AccessActor actor, CancellationToken token) =>
        ExecuteAsync<AccessResult<Guid[]>>(actor, outcome => new(outcome), async ct =>
        {
            var state = await repository.FetchPublicationStateAsync(ct);
            if (ResolveViewer(state.Access, actor.Subject) is null)
                return new(AccessOutcome.Forbidden);

            // No case inputs, premium breakdowns or simulation answers leave the simulator.
            return new(AccessOutcome.Allowed, state.SimulatedFormulaIds);
        }, token);

    public Task<AccessOutcome> SubmitPublicationAsync(AccessActor actor, FormulaSubmission submission,
        CancellationToken token) => WriteAsync(actor, state => workflow.Submit(state, actor.Subject, submission), token);

    public Task<AccessOutcome> ChangePublicationAsync(AccessActor actor, Guid id, string action,
        PublicationChange change, CancellationToken token) =>
        WriteAsync(actor, state => workflow.Change(state, actor.Subject, id, action, change), token);

    private Task<AccessOutcome> WriteAsync(AccessActor actor,
        Func<PublicationState, PublicationDecision> decide, CancellationToken token) =>
        ExecuteAsync(actor, outcome => outcome, ct => repository.ChangePublicationAsync(
            state => ResolveViewer(state.Access, actor.Subject) is null
                ? new(AccessOutcome.Forbidden) : decide(state), ct), token);

    private AuthorityActor? ResolveViewer(AccessSnapshot access, string subject)
    {
        // Generic queue readers cannot inspect the components of a rating formula.
        if (AccessPolicy.AuthorizedActor(access, subject, AccessPolicy.RatesManage) is null &&
            AccessPolicy.AuthorizedActor(access, subject, DemoApprovals.Approve) is null)
            return null;

        return demo.Resolve(access, subject);
    }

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
