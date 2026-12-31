using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Publications;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Api.Tests.Publications;

internal static class PublicationExamples
{
    internal const string Maker = "pas-staff", Checker = "pas-admin";
    internal const long Revision = 2;
    internal static readonly DateOnly Start = new(2030, 7, 1);
    internal static readonly ProductVersion Product = (ProductDraft.CreateDefaults() with
    {
        EffectiveFrom = Start, CoverBands = ["A"], MinimumCriticalIllnessGbp = 1000, MaximumCriticalIllnessGbp = 50000
    }).CreateVersion("staff@example.test") with { Status = "Pending" };
    internal static readonly RateVersionSummary Rate = new(Guid.NewGuid(), Product.ProductVersionId,
        Start, null, "Pending", 5, "staff@example.test");
    internal static readonly PublicationRow Pending = new(Guid.NewGuid(), Product.ProductVersionId, null,
        "Pending", Maker, "staff@example.test", null, Revision, null, "staff@example.test", DateTime.UnixEpoch,
        "staff@example.test");

    internal static PublicationWorkflow Workflow()
    {
        var demo = new DemoApprovals
        {
            MaximumAmount = 1_000m,
            People = { [Maker] = new(null, null), [Checker] = new(null, null) },
            RequiresApproval =
            {
                [ApprovalTransaction.ProductPublication] = true,
                [ApprovalTransaction.RateChange] = true
            }
        };
        return new(new ApprovalWorkflow(new AuthorityPolicy(), demo));
    }

    internal static string[] Grants =>
        [DemoApprovals.Fetch, DemoApprovals.Submit, DemoApprovals.Approve, AccessPolicy.ProductsManage, AccessPolicy.RatesManage];

    internal static PublicationState State(string[]? grants = null)
    {
        ManagedUser maker = new(Maker, "staff@example.test", "Staff", ["Office"], null, true, 1);
        ManagedUser checker = new(Checker, "admin@example.test", "Admin", ["Office"], null, true, 1);
        var access = new AccessSnapshot([maker, checker], [new("Office", grants ?? Grants, 1)]);
        return new(access, [Pending], [Product], [Rate]);
    }
}
