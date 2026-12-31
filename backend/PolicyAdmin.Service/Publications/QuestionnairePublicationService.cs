using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service.Publications;

internal sealed class QuestionnairePublicationService(IQuestionnairePublicationRepository repository,
    IAuthorityPolicy policy, DemoApprovals demo) : IQuestionnairePublicationService
{
    private readonly QuestionnairePublicationWorkflow workflow = new(new ApprovalWorkflow(policy, demo));
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);

    public Task<AccessResult<QuestionnairePublicationItem[]>> FetchPublicationsAsync(AccessActor actor,
        CancellationToken token) => ExecuteAsync<AccessResult<QuestionnairePublicationItem[]>>(actor,
        outcome => new(outcome), async ct =>
        {
            var state = await repository.FetchPublicationsAsync(ct);
            var viewer = ResolveViewer(state.Access, actor.Subject);
            if (viewer is null)
                return new(AccessOutcome.Forbidden);

            return new(AccessOutcome.Allowed, state.Rows.Select(row => workflow.Describe(state, row, viewer)).ToArray());
        }, token);

    public Task<AccessOutcome> SubmitPublicationAsync(AccessActor actor, QuestionnaireSubmission submission,
        CancellationToken token) => WriteAsync(actor, state => workflow.Submit(state, actor.Subject, submission), token);

    public Task<AccessOutcome> ChangePublicationAsync(AccessActor actor, Guid id, string action,
        PublicationChange change, CancellationToken token) =>
        WriteAsync(actor, state => workflow.Change(state, actor.Subject, id, action, change), token);

    private Task<AccessOutcome> WriteAsync(AccessActor actor,
        Func<QuestionnairePublicationState, QuestionnairePublicationDecision> decide, CancellationToken token) =>
        ExecuteAsync(actor, outcome => outcome, ct => repository.ChangePublicationAsync(
            state => ResolveViewer(state.Access, actor.Subject) is null
                ? new(AccessOutcome.Forbidden) : decide(state), ct), token);

    private AuthorityActor? ResolveViewer(AccessSnapshot access, string subject)
    {
        // Generic queue readers cannot inspect confidential underwriting rules.
        if (AccessPolicy.AuthorizedActor(access, subject, AccessPolicy.ProductsManage) is null &&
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
