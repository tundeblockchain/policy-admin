using Moq;
using PolicyAdmin.Api.Tests.Quotations;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Questionnaires;
using PolicyAdmin.Service.Quotations;
using Xunit;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed class DisclosureWorkflowTests
{
    private const string Reference = "APP-000001";
    private const int First = 1, Second = 2;
    private readonly QuoteFixture fixture = new("agency", [Calculate, "customers.fetch",
        AccessPolicy.ApplicationsManage, "medical.fetch"]);
    private readonly Mock<TimeProvider> clock = new();
    private readonly DateTimeOffset expiry = DateTimeOffset.UnixEpoch.AddDays(1);
    private readonly QuoteAccess access;
    private readonly DisclosureWorkflow workflow;
    private ApplicationRevisionRow[] history = [new(1, null,
        [Life(First, "Private"), Life(Second, "Retained")], "staff", DateTimeOffset.UnixEpoch)];

    private static ApplicationLifeRow Life(int life, string answer) =>
        new(life, [new("note", 0, [answer])], true, true, null, null, null, []);

    public DisclosureWorkflowTests()
    {
        clock.Setup(c => c.GetUtcNow()).Returns(expiry.AddTicks(-1));
        access = QuoteAccess.Resolve(fixture.Snapshot.Access, fixture.Actor, true, AccessPolicy.ApplicationsManage)!;
        workflow = new(new QuestionnaireService(), clock.Object, new());
    }

    private async Task SeedAsync()
    {
        var filter = access.Scope!;
        fixture.AllowCustomer(filter, Customer, 35);
        fixture.AllowCustomer(filter, Other, 35);
        fixture.ReturnRates(1m);
        await fixture.Price(Full with { SecondLife = new(false, CustomerReference: Other) });
        var row = fixture.Saved!;
        var form = new QuestionnaireRow(row.ProductVersionId, Guid.NewGuid(),
            [new("note", 1, "Note", "Text", true, [], null, null, null)], "staff", DateTime.UnixEpoch);
        fixture.Transaction.Setup(t => t.FetchApplicationDraftAsync(row.QuoteId))
            .ReturnsAsync(new ApplicationDraftRow(row.QuoteId, Reference, form.QuestionnaireVersionId, expiry,
                row.ChangedBy, DateTimeOffset.UnixEpoch));
        fixture.Transaction.Setup(t => t.FetchQuestionnairePublicationsAsync())
            .ReturnsAsync(new QuestionnairePublicationState(fixture.Snapshot.Access, [], [form], []));
        fixture.Transaction.Setup(t => t.FetchApplicationRevisionsAsync(row.QuoteId)).ReturnsAsync(() => history);
        fixture.Transaction.Setup(t => t.FetchUnderwritingActionsAsync(row.QuoteId)).ReturnsAsync([]);
    }

    private Task<AccessResult<DisclosureSummary>> RunAsync(DisclosureOperation operation, DisclosureRequest request) =>
        workflow.ProcessAsync(fixture.Transaction.Object, access, fixture.Saved!, Reference, operation, request, default);

    [Fact]
    public async Task CannotAmendAnAcceptedSubmission()
    {
        await SeedAsync();
        var submissionId = Guid.NewGuid();
        history = [history[0] with { SubmissionId = submissionId }];
        var acceptance = new UnderwritingActionRow(1, submissionId, (int)UnderwritingOperation.Accept, null,
            null, null, null, null, null, null, null, "Synthetic", expiry, []);
        fixture.Transaction.Setup(t => t.FetchUnderwritingActionsAsync(fixture.Saved!.QuoteId))
            .ReturnsAsync([acceptance]);
        var request = new DisclosureRequest(1, First, [new("note", 0, ["Replacement"])]);
        Assert.True((await RunAsync(DisclosureOperation.Fetch, new())).Data!.ReadOnly);
        Assert.Equal(AccessOutcome.Conflict, (await RunAsync(DisclosureOperation.Preview, request)).Outcome);
        Assert.Equal(AccessOutcome.Conflict, (await RunAsync(DisclosureOperation.Save, request)).Outcome);
    }

    [Fact]
    public async Task BrokerWithMedicalGrantCanReplaceOneLifeWithoutReadingEither()
    {
        await SeedAsync();
        Assert.False(access.CanViewMedical);
        fixture.Transaction.Setup(t => t.SaveApplicationRevisionAsync(fixture.Saved!.QuoteId, 1, null,
            It.IsAny<ApplicationLifeRow[]>(), access.Username))
            .Callback<Guid, int, Guid?, ApplicationLifeRow[], string>((_, revision, _, lives, user) =>
                history = [new(revision + 1, null, lives, user, expiry.AddTicks(-1)), .. history])
            .Returns(Task.CompletedTask);
        var request = new DisclosureRequest(1, First, [new("note", 0, ["Replacement"])]);
        var result = await RunAsync(DisclosureOperation.Save, request);
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        Assert.All(result.Data!.Lives, life => Assert.Empty(life.Answers));
        Assert.False(result.Data.CanSubmit);
        Assert.False(result.Data.Lives[0].Consented);
        Assert.True(result.Data.Lives[1].Consented);
        Assert.Equal("Replacement", history[0].Lives[0].Answers[0].Values[0]);
        Assert.Equal("Retained", history[0].Lives[1].Answers[0].Values[0]);
        Assert.Equal("Private", history[1].Lives[0].Answers[0].Values[0]);
        Assert.Equal(AccessOutcome.Conflict, (await RunAsync(DisclosureOperation.Save, request)).Outcome);
    }

    [Fact]
    public async Task ExpiryIsInclusiveAndOnlyAllowsReadOnlyHistory()
    {
        await SeedAsync();
        Assert.True((await RunAsync(DisclosureOperation.Fetch, new())).Data!.CanSubmit);
        Assert.Equal(AccessOutcome.Invalid, (await RunAsync(DisclosureOperation.Submit, new())).Outcome);
        clock.Setup(c => c.GetUtcNow()).Returns(expiry);
        Assert.False((await RunAsync(DisclosureOperation.Fetch, new())).Data!.CanSubmit);
        foreach (var action in new[] { DisclosureOperation.Preview, DisclosureOperation.Save, DisclosureOperation.Submit })
            Assert.Equal(AccessOutcome.Conflict, (await RunAsync(action, new(1))).Outcome);
    }
}
