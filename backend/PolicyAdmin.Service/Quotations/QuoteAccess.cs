using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Quotations;

internal sealed record QuoteAccess(string Username, CustomerFilter? Scope, bool ShowBreakdown, CustomerFilter QuoteScope)
{
    internal bool CanViewMedical { get; init; }

    internal static bool CanCalculate(AccessActor actor, bool full)
    {
        var profile = actor.Profile;
        return !string.IsNullOrWhiteSpace(actor.Subject) &&
            AccessPolicy.ConsistentScope(profile.Roles, profile.BrokerageId) &&
            !profile.Roles.Any(r => r.Trim().Equals("Broker Read-Only", StringComparison.OrdinalIgnoreCase)) &&
            profile.Permissions.Contains(AccessPolicy.QuotesCalculate) &&
            (!full || CustomerAccess.Scope(actor) is not null);
    }

    internal static QuoteAccess? Resolve(AccessSnapshot snapshot, AccessActor actor, bool full,
        string? additionalGrant = null)
    {
        var user = snapshot.Users.SingleOrDefault(u => u.Uid == actor.Subject);
        if (user is not { Active: true } || user.BrokerageId != actor.Profile.BrokerageId ||
            string.IsNullOrWhiteSpace(user.Username))
            return null;

        // Revoked permissions stop immediately. A concurrent grant cannot broaden the request's scope.
        var permissions = snapshot.Roles.Where(role => user.Roles.Contains(role.Name))
            .SelectMany(role => role.Permissions).Intersect(actor.Profile.Permissions).ToArray();
        var current = new AccessActor(actor.Subject, new(user.DisplayName, user.Roles, permissions, user.BrokerageId));
        if (!CanCalculate(current, full) || additionalGrant is not null && !permissions.Contains(additionalGrant))
            return null;
        var assigned = user.BrokerageId is null || permissions.Contains("brokerage.viewAll") ? null : actor.Subject;
        return new(user.Username, full ? CustomerAccess.Scope(current) : null,
            permissions.Contains(AccessPolicy.QuotesBreakdown), new(user.BrokerageId, assigned))
        {
            CanViewMedical = user.BrokerageId is null && permissions.Contains("medical.fetch")
        };
    }
}
