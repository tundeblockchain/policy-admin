using System.Globalization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Policies;

internal static class MergePolicy
{
    private const string Fetch = "customers.fetch", Edit = "customers.edit", Approve = "customers.approve";
    internal const string Pending = "Pending", Approved = "Approved", Rejected = "Rejected";
    internal static string Token(long revision) => revision.ToString(CultureInfo.InvariantCulture);

    internal static bool Allowed(AccessActor actor, bool proposing)
    {
        var profile = actor.Profile;
        return profile.BrokerageId is null && AccessPolicy.ConsistentScope(profile.Roles, null)
            && profile.Permissions.Contains(Fetch)
            && (proposing ? profile.Roles.Contains(AccessPolicy.Administrator) && profile.Permissions.Contains(Edit)
                : profile.Permissions.Contains(Approve));
    }

    internal static ManagedUser? Authorize(MergeState state, string subject, bool proposing)
    {
        var user = AccessPolicy.AuthorizedActor(state.Access, subject, Fetch);
        if (user is null || (proposing && !user.Roles.Contains(AccessPolicy.Administrator)))
            return null;

        return AccessPolicy.AuthorizedActor(state.Access, subject, proposing ? Edit : Approve);
    }

    internal static AccessResult<MergeComparison> Compare(MergeState state, string survivor, string duplicate)
    {
        if (!state.Customers.TryGetValue(survivor, out var a) || !state.Customers.TryGetValue(duplicate, out var b)
            || !state.Records.TryGetValue(survivor, out var first) || !state.Records.TryGetValue(duplicate, out var second))
            return new(AccessOutcome.Missing);
        if (a.BrokerageId != b.BrokerageId || a.AssignedSubject != b.AssignedSubject ||
            first.Checks != second.Checks || PersonalRelationshipPolicy.ConflictsWithMerge(state, survivor, duplicate))
            return new(AccessOutcome.Conflict);

        return new(AccessOutcome.Allowed, new MergeComparison(first, second, Token(a.Revision),
            Token(b.Revision), MergeFields.Differences(first, second)));
    }

    internal static MergeComparison? Current(MergeState state, MergeRow row)
    {
        var comparison = Compare(state, row.Survivor, row.Duplicate).Data;
        if (row.Status != Pending || comparison is null || row.Survivor == row.Duplicate ||
            comparison.SurvivorRevision != Token(row.SurvivorRevision) ||
            comparison.DuplicateRevision != Token(row.DuplicateRevision) ||
            !MergeFields.Valid(comparison.Fields, MergeFields.Choices(row)))
            return null;

        return comparison;
    }

    internal static bool Independent(ManagedUser checker, MergeRow row) =>
        checker.Uid != row.Maker && !string.Equals(checker.Username, row.MakerName, StringComparison.OrdinalIgnoreCase);
}
