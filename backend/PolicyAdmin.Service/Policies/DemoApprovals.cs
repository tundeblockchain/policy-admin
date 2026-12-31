using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Policies;

// Illustrative limits apply only to named synthetic human identities in the emulator.
public sealed class DemoApprovals
{
    public decimal MaximumAmount { get; set; }

    public void Validate()
    {
        if (MaximumAmount <= 0 || !GbpPrecision.IsRepresentable(MaximumAmount))
            throw new InvalidOperationException("DemoApprovals:MaximumAmount must be a positive, precise GBP amount.");
    }

    public Dictionary<string, Limits> People { get; set; } = [];
    public Dictionary<ApprovalTransaction, bool> RequiresApproval { get; set; } = [];

    public sealed record Limits(decimal? Underwriting, decimal? Claims);

    internal const string Fetch = "approvals.fetch", Submit = "approvals.submit", Approve = "approvals.approve";
    private static readonly HashSet<ApprovalTransaction> Transactions = Enum.GetValues<ApprovalTransaction>().ToHashSet();
    private static readonly HashSet<ApprovalTransaction> None = [];

    internal AuthorityActor? Resolve(AccessSnapshot access, string uid)
    {
        if (!People.TryGetValue(uid, out var limits) ||
            AccessPolicy.AuthorizedActor(access, uid, Fetch) is null)
            return null;

        var saved = access.Limits.SingleOrDefault(item => item.Uid == uid);
        if (saved is not null)
            limits = new Limits(saved.Underwriting, saved.Claims);

        return new AuthorityActor(uid, true,
            AccessPolicy.AuthorizedActor(access, uid, Submit) is null ? None : Transactions,
            AccessPolicy.AuthorizedActor(access, uid, Approve) is null ? None : Transactions,
            limits.Underwriting, limits.Claims);
    }
}
