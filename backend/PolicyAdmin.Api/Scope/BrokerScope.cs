using PolicyAdmin.Api.Auth;

namespace PolicyAdmin.Api.Scope;

// Loaded from persistence, never bound from a route, request body or query string.
internal sealed record RecordAssignment(string BrokerageId, string? AssignedSubject);

internal sealed class BrokerScope
{
    private readonly string subject;
    private readonly string brokerage;
    private readonly HashSet<string> grants;
    private readonly bool readOnly;

    private BrokerScope(string subject, string brokerage, AccessProfile profile)
    {
        this.subject = subject;
        this.brokerage = brokerage;
        grants = new HashSet<string>(profile.Permissions, StringComparer.Ordinal);
        readOnly = profile.Roles.Any(role =>
            string.Equals(role.Trim(), "Broker Read-Only", StringComparison.OrdinalIgnoreCase));
    }

    public static BrokerScope? Resolve(string? verifiedSubject, AccessProfile? profile)
    {
        if (string.IsNullOrWhiteSpace(verifiedSubject) ||
            profile is not { Roles.Length: > 0, Permissions: not null } ||
            string.IsNullOrWhiteSpace(profile.BrokerageId) ||
            profile.Roles.Any(string.IsNullOrWhiteSpace))
            return null;

        return new BrokerScope(verifiedSubject, profile.BrokerageId, profile);
    }

    public bool CanFetch(RecordAssignment record) =>
        grants.Contains("customers.fetch") && Includes(record);

    public bool CanEdit(RecordAssignment record) =>
        !readOnly && grants.Contains("customers.edit") && Includes(record);

    public bool CanReadMedical(RecordAssignment record) =>
        grants.Contains("medical.fetch") && CanFetch(record);

    public bool CanIssue(RecordAssignment record, bool underwritingCompleted, bool issuancePermitted) =>
        !readOnly && grants.Contains("policies.issue") && Includes(record) &&
        underwritingCompleted && issuancePermitted;

    private bool Includes(RecordAssignment record) =>
        record.BrokerageId == brokerage &&
        (record.AssignedSubject == subject || grants.Contains("brokerage.viewAll"));
}
