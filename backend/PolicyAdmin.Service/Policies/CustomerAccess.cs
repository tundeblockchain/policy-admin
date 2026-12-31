using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Policies;

internal static class CustomerAccess
{
    internal static CustomerFilter? Scope(AccessActor actor)
    {
        var profile = actor.Profile;
        if (!profile.Permissions.Contains("customers.fetch") ||
            !AccessPolicy.ConsistentScope(profile.Roles, profile.BrokerageId))
            return null;

        if (profile.BrokerageId is null)
            return new(null, null);

        if (BrokerScope.Resolve(actor.Subject, profile) is null)
            return null;

        return new(profile.BrokerageId, profile.Permissions.Contains("brokerage.viewAll") ? null : actor.Subject);
    }

    internal static bool CanEdit(AccessActor actor) =>
        actor.Profile.BrokerageId is null && actor.Profile.Permissions.Contains("customers.fetch") &&
        actor.Profile.Permissions.Contains("customers.edit") &&
        AccessPolicy.ConsistentScope(actor.Profile.Roles, null);

    internal static string? Editor(AccessSnapshot snapshot, AccessActor actor) =>
        AccessPolicy.AuthorizedActor(snapshot, actor.Subject, "customers.fetch") is null
            ? null : AccessPolicy.AuthorizedActor(snapshot, actor.Subject, "customers.edit")?.Username;
}
