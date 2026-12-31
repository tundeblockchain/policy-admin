using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class PublicationApprovalTests
{
    [Theory]
    [InlineData("Product", "products.manage")]
    [InlineData("Rate", "rates.manage")]
    public void SubmissionsBindTheRealDraftAndRequireCurrentGrants(string kind, string grant)
    {
        var id = kind == "Product" ? Product.ProductVersionId : Rate.RateVersionId;
        var state = State() with
        {
            Products = [Product with { Status = "Draft" }], Rates = [Rate with { Status = "Draft" }], Rows = []
        };
        var workflow = Workflow();
        var result = workflow.Submit(state, Maker, new(kind, id));
        Assert.Equal(Allowed, result.Outcome);
        Assert.Equal("Pending", result.Write!.Status);
        Assert.Equal(Product.ProductVersionId, result.Write.ProductVersionId);
        Assert.Equal(kind == "Rate" ? Rate.RateVersionId : (Guid?)null, result.Write.RateVersionId);
        var revoked = state with { Access = State(Grants.Except([grant]).ToArray()).Access };
        Assert.Equal(Forbidden, workflow.Submit(revoked, Maker, new(kind, id)).Outcome);
        Assert.Equal(Conflict, workflow.Submit(State(), Maker, new(kind, id)).Outcome);
        Assert.Equal(Missing, workflow.Submit(state, Maker, new(kind, Guid.NewGuid())).Outcome);
    }

    [Theory]
    [InlineData("approve", "Published", null)]
    [InlineData("reject", "Rejected", "Incorrect limits")]
    [InlineData("refer", "Referred", "Explain terms")]
    public void OnlyIndependentAuthorisedCheckersCanReview(string operation, string expected, string? reason)
    {
        PublicationDecision Change(PublicationState state, string user, long revision) =>
            Workflow().Change(state, user, Pending.Id, operation, new(revision, reason));

        var result = Change(State(), Checker, Revision);
        Assert.Equal(Allowed, result.Outcome);
        Assert.Equal(expected, result.Write!.Status);
        Assert.Equal(Checker, result.Write.CheckerUid);
        Assert.Equal(reason, result.Write.Reason);
        Assert.Equal(Forbidden, Change(State(), Maker, Revision).Outcome);
        var creator = State() with { Rows = [Pending with { CreatedBy = "ADMIN@example.test" }] };
        Assert.Equal(Forbidden, Change(creator, Checker, Revision).Outcome);
        Assert.Equal(Forbidden, Change(State(["approvals.fetch"]), Checker, Revision).Outcome);
        Assert.Equal(Conflict, Change(State(), Checker, Revision - 1).Outcome);
        Assert.Equal(Invalid, Workflow().Change(State(), Checker, Pending.Id, "reject", new(Revision, " ")).Outcome);
    }

    [Fact]
    public void OnlyMakerCanWithdrawAndResubmitOnReferral()
    {
        var workflow = Workflow();
        var withdrawal = workflow.Change(State(), Maker, Pending.Id, "withdraw", new(Revision));
        Assert.Equal("Withdrawn", withdrawal.Write!.Status);
        Assert.Equal(Forbidden, workflow.Change(State(), Checker, Pending.Id, "withdraw", new(Revision)).Outcome);
        Assert.Equal(Conflict, workflow.Change(State(), Maker, Pending.Id, "resubmit", new(Revision)).Outcome);
        var referred = State() with { Rows = [Pending with { Status = "Referred" }] };
        var submitted = workflow.Change(referred, Maker, Pending.Id, "resubmit", new(Revision, "Confirmed"));
        Assert.Equal("Pending", submitted.Write!.Status);
        Assert.Equal(Revision, submitted.Write.Revision);
        Assert.Equal(Product.ProductVersionId, submitted.Write.ProductVersionId);
    }

    [Fact]
    public void MakerCanWithdrawReferredRatesAfterProductClosureOnlyWithCurrentRevision()
    {
        var workflow = Workflow();
        var row = Pending with { Status = "Referred", RateVersionId = Rate.RateVersionId };
        var state = State() with
        {
            Rows = [row], Products = [Product with { Status = "Published", EffectiveTo = Start.AddDays(1) }]
        };
        var viewer = new AuthorityActor(Maker, true, new HashSet<ApprovalTransaction> { ApprovalTransaction.RateChange },
            new HashSet<ApprovalTransaction>(), null, null);
        var item = workflow.Describe(state, row, viewer);
        Assert.True(item.CanWithdraw);
        Assert.False(item.CanResubmit);
        Assert.Equal(Conflict, workflow.Change(state, Maker, row.Id, "resubmit", new(Revision)).Outcome);
        Assert.Equal(Conflict, workflow.Change(state, Maker, row.Id, "withdraw", new(Revision - 1)).Outcome);
        Assert.Equal(Forbidden, workflow.Change(state, Checker, row.Id, "withdraw", new(Revision)).Outcome);
        Assert.Equal("Withdrawn", workflow.Change(state, Maker, row.Id, "withdraw", new(Revision)).Write!.Status);
    }

    [Fact]
    public void RateApprovalRequiresPublishedProductWithCompatibleDates()
    {
        var pendingRate = Pending with { RateVersionId = Rate.RateVersionId };
        var published = Product with { Status = "Published" };
        PublicationDecision Approve(ProductVersion product) => Workflow().Change(
            State() with { Rows = [pendingRate], Products = [product] }, Checker, Pending.Id, "approve", new(Revision));
        Assert.Equal(Conflict, Approve(Product).Outcome);
        Assert.Equal(Conflict, Approve(published with { EffectiveTo = Start.AddYears(1) }).Outcome);
        Assert.Equal(Allowed, Approve(published).Outcome);
    }
}
