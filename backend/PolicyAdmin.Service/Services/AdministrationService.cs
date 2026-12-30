using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Services;

internal sealed class AdministrationService(IAccessRepository repository) : IAdministrationService
{
    public Task<AccessResult<ManagedUser[]>> UsersAsync(AccessActor actor, CancellationToken token) =>
        ReadAsync(actor, AccessPolicy.UsersFetch, state => state.Users, token);

    public Task<AccessResult<RoleCatalog>> RolesAsync(AccessActor actor, CancellationToken token) =>
        ReadAsync(actor, AccessPolicy.RolesFetch, state => new RoleCatalog(state.Roles, AccessPolicy.Permissions), token);

    public Task<AccessOutcome> CreateRoleAsync(AccessActor actor, RoleChange change, CancellationToken token) =>
        ChangeAsync(actor, change, change.Revision is null, token);

    public Task<AccessOutcome> UpdateRoleAsync(AccessActor actor, RoleChange change, CancellationToken token) =>
        ChangeAsync(actor, change, change.Revision is > 0, token);

    public Task<AccessOutcome> UpdateUserAsync(AccessActor actor, Assignment change, CancellationToken token) =>
        ChangeAsync(actor, change, change.Revision > 0, token);

    private Task<AccessResult<T>> ReadAsync<T>(AccessActor actor, string permission,
        Func<AccessSnapshot, T> project, CancellationToken cancellation) where T : class =>
        ExecuteAsync<AccessResult<T>>(actor, permission, outcome => new(outcome), async token =>
        {
            var state = await repository.ReadAsync(token);
            if (AccessPolicy.AuthorizedActor(state, actor.Subject, permission) is null)
                return new(AccessOutcome.Forbidden);

            return new(AccessOutcome.Allowed, project(state));
        }, cancellation);

    private Task<AccessOutcome> ChangeAsync(AccessActor actor, AccessChange change, bool validRevision,
        CancellationToken cancellation)
    {
        var permission = change is Assignment ? AccessPolicy.UsersEdit : AccessPolicy.RolesEdit;
        return ExecuteAsync<AccessOutcome>(actor, permission, outcome => outcome, async token =>
        {
            if (!validRevision)
                return AccessOutcome.Invalid;

            return await repository.ChangeAsync(change,
                state => AccessPolicy.Authorize(state, actor.Subject, change), token);
        }, cancellation);
    }

    private static async Task<T> ExecuteAsync<T>(AccessActor actor, string permission, Func<AccessOutcome, T> failure,
        Func<CancellationToken, Task<T>> operation, CancellationToken cancellation)
    {
        if (actor.Profile.BrokerageId is not null || !actor.Profile.Permissions.Contains(permission))
            return failure(AccessOutcome.Forbidden);

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeSpan.FromSeconds(8));
        try
        {
            return await operation(deadline.Token);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return failure(AccessOutcome.Unavailable);
        }
        catch (Exception error) when (error is DbException or TimeoutException or DataException)
        {
            return failure(AccessOutcome.Unavailable);
        }
    }
}
