using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Publications;
using PolicyAdmin.Service.Services;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class FormulaPublicationTests
{
    internal static readonly FormulaVersion Formula = new(Guid.NewGuid(), Product.ProductVersionId,
        0m, 0m, "AwayFromZero", [], Pending.Maker, DateTime.UnixEpoch);
    internal static readonly FormulaSubmission Submission = new(Formula.FormulaVersionId, Start, null);
    internal static readonly FormulaPublicationRow Attempt = new(Guid.NewGuid(), Product.ProductVersionId,
        Formula.FormulaVersionId, Start, null, "Pending", Maker, Pending.Maker, null, null, Pending.CreatedBy,
        Pending.Maker, DateTime.UnixEpoch, Revision);
    internal static PublicationState Snapshot(string status = "Pending", string[]? grants = null) =>
        State(grants) with
        {
            Products = [Product with { Status = "Published" }],
            FormulaRows = [Attempt with { Status = status }],
            Formulas = [Formula],
            SimulatedFormulaIds = [Formula.FormulaVersionId]
        };

    private readonly FormulaPublicationWorkflow workflow = new(new ApprovalWorkflow(new AuthorityPolicy(),
        new DemoApprovals
        {
            People = { [Maker] = new(null, null), [Checker] = new(null, null) },
            RequiresApproval = { [ApprovalTransaction.RateChange] = true }
        }));

    [Fact]
    public void RequiresExactSimulationEvidenceAndPublishedProductAtSubmissionAndApproval()
    {
        var absent = Snapshot("Rejected") with { SimulatedFormulaIds = [Guid.NewGuid()] };
        Assert.Equal(Conflict, workflow.Submit(absent, Maker, Submission).Outcome);
        var draft = Snapshot("Rejected") with { Products = [Product] };
        Assert.Equal(Conflict, workflow.Submit(draft, Maker, Submission).Outcome);
        var untested = Snapshot() with { SimulatedFormulaIds = [] };
        Assert.Equal(Conflict, workflow.Change(untested, Checker, Attempt.Id, "approve", new(Revision)).Outcome);
        var unpublished = Snapshot() with { Products = [Product] };
        Assert.Equal(Conflict, workflow.Change(unpublished, Checker, Attempt.Id, "approve", new(Revision)).Outcome);
        Assert.Equal(Allowed, workflow.Change(unpublished, Checker, Attempt.Id, "reject", new(Revision, "Invalid")).Outcome);
    }

    [Fact]
    public void RejectsPeriodsThatExceedTheLinkedProduct()
    {
        var end = Start.AddYears(1);
        var product = Product with { Status = "Published", EffectiveTo = end };
        var state = Snapshot("Withdrawn") with { Products = [product] };
        Assert.Equal(Invalid, workflow.Submit(state, Maker, Submission with { EffectiveTo = Start }).Outcome);
        Assert.Equal(Conflict, workflow.Submit(state, Maker, Submission).Outcome);
        Assert.Equal(Conflict, workflow.Submit(state, Maker, Submission with { EffectiveTo = end.AddDays(1) }).Outcome);
        Assert.Equal(Allowed, workflow.Submit(state, Maker, Submission with { EffectiveTo = end }).Outcome);
    }

    [Theory]
    [InlineData("Pending")]
    [InlineData("Published")]
    [InlineData("Referred")]
    public void BlocksDuplicateAttempts(string status) =>
        Assert.Equal(Conflict, workflow.Submit(Snapshot(status), Maker, Submission).Outcome);

    [Theory]
    [InlineData("approve")]
    [InlineData("reject")]
    [InlineData("refer")]
    public void NeitherMakerNorFormulaAuthorMayCheck(string operation)
    {
        var author = Snapshot() with { FormulaRows = [Attempt with { CreatedBy = "ADMIN@example.test" }] };
        Assert.Equal(Forbidden, workflow.Change(Snapshot(), Maker, Attempt.Id, operation, new(Revision, "Test")).Outcome);
        Assert.Equal(Forbidden, workflow.Change(author, Checker, Attempt.Id, operation, new(Revision, "Test")).Outcome);
    }

    [Fact]
    public void OnlyMakerCanResubmitOrWithdrawAReferral()
    {
        var state = Snapshot("Referred");
        var row = workflow.Change(Snapshot(), Checker, Attempt.Id, "refer", new(Revision, "Review"));
        Assert.Equal("Referred", row.FormulaWrite!.Status);
        Assert.Equal("Pending", workflow.Change(state, Maker, Attempt.Id, "resubmit", new(Revision)).FormulaWrite!.Status);
        Assert.Equal("Withdrawn", workflow.Change(state, Maker, Attempt.Id, "withdraw", new(Revision)).FormulaWrite!.Status);
        Assert.Equal(Forbidden, workflow.Change(state, Checker, Attempt.Id, "resubmit", new(Revision)).Outcome);
    }

    [Fact]
    public void OnlyOpenPreviousPublicationCanCloseWhenApprovingSuccessor()
    {
        var prior = Attempt with { Id = Guid.NewGuid(), FormulaVersionId = Guid.NewGuid(), Status = "Published" };
        var cutover = Start.AddYears(1);
        var next = Attempt with { EffectiveFrom = cutover };
        var state = Snapshot() with { FormulaRows = [next, prior] };
        var decision = workflow.Change(state, Checker, next.Id, "approve", new(Revision));
        Assert.Equal("Published", decision.FormulaWrite!.Status);
        Assert.Equal(prior.Id, decision.FormulaClosure!.Id);
        Assert.Equal(cutover, decision.FormulaClosure.EffectiveTo);
        Assert.Equal(next.Id, decision.FormulaClosure.FormulaSuccessorId);
        var overlap = state with { FormulaRows = [next, prior with { EffectiveTo = cutover.AddDays(1) }] };
        Assert.Equal(Conflict, workflow.Change(overlap, Checker, next.Id, "approve", new(Revision)).Outcome);
    }

    [Fact]
    public void ProductReplacementClosesItsFormulaButCannotEraseScheduledTerms()
    {
        var prior = Product with { Status = "Published" };
        var next = Product with { ProductVersionId = Guid.NewGuid(), EffectiveFrom = Start.AddYears(1) };
        var request = Pending with { Id = Guid.NewGuid(), ProductVersionId = next.ProductVersionId };
        var state = Snapshot("Published") with
        {
            Products = [prior, next],
            Rows = [Pending with { Status = "Published" }, request]
        };
        var result = Workflow().Change(state, Checker, request.Id, "approve", new(Revision));
        Assert.Equal(Pending.Id, result.FormulaClosure!.ProductClosureId);
        Assert.Equal(next.EffectiveFrom, result.FormulaClosure.EffectiveTo);
        var future = Attempt with { Status = "Published", EffectiveFrom = next.EffectiveFrom };
        Assert.Equal(Conflict, Workflow().Change(state with { FormulaRows = [future] }, Checker,
            request.Id, "approve", new(Revision)).Outcome);
    }
}
