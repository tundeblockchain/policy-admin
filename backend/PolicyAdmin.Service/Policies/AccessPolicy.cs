using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Policies;

internal static class AccessPolicy
{
    internal const string ProductsManage = "products.manage", RatesManage = "rates.manage";
    internal const string QuotesCalculate = "quotes.calculate", QuotesBreakdown = "quotes.breakdown";
    internal const string ApplicationsManage = "applications.manage";
    internal const string UnderwritingManage = "underwriting.manage", OffersAccept = "offers.accept";
    internal const string UsersFetch = "users.fetch", UsersEdit = "users.edit";
    internal const string RolesFetch = "roles.fetch", RolesEdit = "roles.edit";
    internal const string Administrator = "System Administrator";

    internal static readonly string[] Permissions =
    [
        "dashboard.view", "internal.view", UsersFetch, UsersEdit, "users.approve",
        RolesFetch, RolesEdit, "roles.approve", "customers.fetch", "customers.edit",
        "customers.approve", "brokerage.viewAll", "medical.fetch", "policies.issue",
        ProductsManage, RatesManage, QuotesCalculate, QuotesBreakdown, ApplicationsManage,
        DemoApprovals.Fetch, DemoApprovals.Submit, DemoApprovals.Approve, UnderwritingManage, OffersAccept
    ];

    private static readonly string[] AdminGrants = [UsersFetch, UsersEdit, RolesFetch, RolesEdit];
    private static readonly string[] SensitiveGrants =
        [.. AdminGrants, ProductsManage, RatesManage, DemoApprovals.Fetch, DemoApprovals.Submit, DemoApprovals.Approve,
            "customers.fetch", "customers.edit", "customers.approve", "brokerage.viewAll",
            QuotesCalculate, QuotesBreakdown, ApplicationsManage, "medical.fetch", UnderwritingManage, OffersAccept];
    private static readonly string[] BrokerRoles = ["Broker", "Broker Administrator", "Broker Read-Only"];

    internal static bool IsBroker(string role) =>
        BrokerRoles.Contains(role.Trim(), StringComparer.OrdinalIgnoreCase);

    internal static bool IsBrokerGrant(string permission, bool readOnly) =>
        permission is "dashboard.view" or "customers.fetch" or "brokerage.viewAll" or "medical.fetch" ||
        (!readOnly && permission is "customers.edit" or "customers.approve" or "policies.issue" or
            QuotesCalculate or QuotesBreakdown or ApplicationsManage or OffersAccept);

    internal static bool ConsistentScope(string[] roles, string? brokerage) =>
        brokerage is null ? !roles.Any(IsBroker)
            : !string.IsNullOrWhiteSpace(brokerage) && roles.Length > 0 && roles.All(IsBroker);

    private static bool IsAdministrator(ManagedUser user) => user.Active && user.BrokerageId is null &&
        !string.IsNullOrWhiteSpace(user.Username) && user.Roles.Contains(Administrator) && ConsistentScope(user.Roles, user.BrokerageId);

    internal static ManagedUser? AuthorizedActor(AccessSnapshot state, string uid, string permission)
    {
        var user = state.Users.SingleOrDefault(candidate => candidate.Uid == uid);
        if (user is not { Active: true, BrokerageId: null } ||
            string.IsNullOrWhiteSpace(user.Username) || user.Roles.Any(IsBroker))
            return null;

        return state.Roles.Any(role => user.Roles.Contains(role.Name) && role.Permissions.Contains(permission))
            ? user : null;
    }

    internal static Decision Authorize(AccessSnapshot state, string uid, AccessChange change)
    {
        var permission = change is Assignment ? UsersEdit : RolesEdit;
        var actor = AuthorizedActor(state, uid, permission);
        if (actor is null)
            return new(AccessOutcome.Forbidden);

        var admin = IsAdministrator(actor);
        var outcome = change switch
        {
            RoleChange role => CheckRole(state.Roles, role, admin),
            Assignment assignment => CheckUser(state, assignment, admin),
            _ => AccessOutcome.Invalid
        };
        return new(outcome, outcome == AccessOutcome.Allowed ? actor.Username : null);
    }

    private static bool Privileged(ManagedRole role) =>
        role.Name == Administrator || role.Permissions.Intersect(SensitiveGrants).Any();

    private static AccessOutcome CheckRole(ManagedRole[] roles, RoleChange change, bool admin)
    {
        var (name, grants, revision) = change;
        if (string.IsNullOrWhiteSpace(name) || name != name.Trim() || name.Any(char.IsControl) ||
            grants is null || grants.Distinct().Count() != grants.Length || grants.Except(Permissions).Any())
            return AccessOutcome.Invalid;

        var existing = roles.SingleOrDefault(role => role.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (revision is null && existing is not null)
            return AccessOutcome.Conflict;
        if (revision is not null && existing?.Name != name)
            return AccessOutcome.Missing;
        if (existing?.Revision != revision)
            return AccessOutcome.Conflict;

        if (!admin && ((existing is not null && Privileged(existing)) || grants.Intersect(SensitiveGrants).Any()))
            return AccessOutcome.Forbidden;
        if (IsBroker(name) && grants.Any(g => !IsBrokerGrant(g, name == "Broker Read-Only")))
            return AccessOutcome.Invalid;
        if (name == Administrator && AdminGrants.Except(grants).Any())
            return AccessOutcome.Conflict;
        return AccessOutcome.Allowed;
    }

    private static AccessOutcome CheckUser(AccessSnapshot state, Assignment change, bool admin)
    {
        var (uid, roles, active, revision) = change;
        if (string.IsNullOrWhiteSpace(uid) || active is null || roles is null ||
            roles.Distinct().Count() != roles.Length || roles.Except(state.Roles.Select(r => r.Name)).Any())
            return AccessOutcome.Invalid;
        var target = state.Users.SingleOrDefault(user => user.Uid == uid);
        if (target is null)
            return AccessOutcome.Missing;
        if (target.Revision != revision)
            return AccessOutcome.Conflict;
        if (!ConsistentScope(roles, target.BrokerageId))
            return AccessOutcome.Invalid;
        if (active.Value && roles.Contains(Administrator) && string.IsNullOrWhiteSpace(target.Username))
            return AccessOutcome.Invalid;

        if (!admin && state.Roles.Any(role => Privileged(role) &&
            (target.Roles.Contains(role.Name) || roles.Contains(role.Name))))
            return AccessOutcome.Forbidden;

        if (IsAdministrator(target) && (!active.Value || !roles.Contains(Administrator)) &&
            !state.Users.Any(other => other.Uid != uid && IsAdministrator(other)))
            return AccessOutcome.Conflict;
        return AccessOutcome.Allowed;
    }
}
