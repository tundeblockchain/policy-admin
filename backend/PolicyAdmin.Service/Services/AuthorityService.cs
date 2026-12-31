using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Services;

internal sealed class AuthorityService(IAuthorityRepository repository, DemoApprovals demo) : IAuthorityService
{
    private const long InitialRevision = 0;

    private static bool CanManage(AccessActor actor) =>
        actor.Profile.BrokerageId is null &&
        actor.Profile.Roles.Contains(AccessPolicy.Administrator) &&
        actor.Profile.Permissions.Contains(AccessPolicy.UsersFetch) &&
        actor.Profile.Permissions.Contains(AccessPolicy.UsersEdit);

    private static ManagedUser? Administrator(AccessSnapshot state, string subject)
    {
        var actor = AccessPolicy.AuthorizedActor(state, subject, AccessPolicy.UsersEdit);
        return actor is not null && actor.Roles.Contains(AccessPolicy.Administrator) &&
            AccessPolicy.AuthorizedActor(state, subject, AccessPolicy.UsersFetch) is not null ? actor : null;
    }

    private bool Eligible(ManagedUser user, string subject) =>
        user.Uid != subject && user.Active && user.BrokerageId is null &&
        AccessPolicy.ConsistentScope(user.Roles, null) && demo.People.ContainsKey(user.Uid);

    private AuthorityLimit Current(AccessSnapshot state, string uid)
    {
        var defaults = demo.People[uid];
        return state.Limits.SingleOrDefault(row => row.Uid == uid) ??
            new AuthorityLimit(uid, defaults.Underwriting ?? 0m, defaults.Claims ?? 0m, InitialRevision);
    }

    public async Task<AccessResult<AuthorityLimit[]>> ListAsync(AccessActor actor, CancellationToken token)
    {
        if (!CanManage(actor))
            return new(AccessOutcome.Forbidden);

        if (demo.People.Count == 0)
            return new(AccessOutcome.Allowed, []);

        var state = await repository.ReadAsync(token);
        if (Administrator(state, actor.Subject) is null)
            return new(AccessOutcome.Forbidden);

        var rows = state.Users.Where(user => Eligible(user, actor.Subject))
            .Select(user => Current(state, user.Uid)).ToArray();
        return new(AccessOutcome.Allowed, rows);
    }

    public Task<AccessOutcome> SaveAsync(AccessActor actor, AuthorityLimit limit, CancellationToken token)
    {
        if (!CanManage(actor) || demo.People.Count == 0 || actor.Subject == limit.Uid)
            return Task.FromResult(AccessOutcome.Forbidden);

        if (!GbpPrecision.IsRepresentable(limit.Underwriting) || !GbpPrecision.IsRepresentable(limit.Claims) ||
            limit.Revision < InitialRevision)
            return Task.FromResult(AccessOutcome.Invalid);

        return repository.ChangeAsync(limit, state =>
        {
            var admin = Administrator(state, actor.Subject);
            if (admin is null)
                return new(AccessOutcome.Forbidden);
            if (!state.Users.Any(user => user.Uid == limit.Uid && Eligible(user, actor.Subject)))
                return new(AccessOutcome.Missing);

            var previous = Current(state, limit.Uid);
            if (previous.Revision != limit.Revision)
                return new(AccessOutcome.Conflict);
            if (previous == limit)
                return new(AccessOutcome.Invalid);

            return new(AccessOutcome.Allowed, admin.Username, previous.Underwriting, previous.Claims);
        }, token);
    }
}
