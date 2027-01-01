using Moq;
using PolicyAdmin.Api.Tests.Quotations;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Policies;
using Xunit;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed class OpenApplicationTests
{
    private const string Reference = "APP-000001";
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch.AddDays(100);
    private static readonly CustomerFilter Staff = new(null, null);
    private readonly QuoteFixture fixture = new(grants: [Calculate, "customers.fetch", AccessPolicy.ApplicationsManage]);
    private readonly Guid questionnaire = Guid.NewGuid();
    private readonly Mock<TimeProvider> clock = new();
    private readonly ApplicationService service;

    public OpenApplicationTests()
    {
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        service = new(fixture.Repository.Object, new() { ValidityDays = 7 }, clock.Object);
        fixture.Repository.Setup(r => r.ExecuteQuoteChangeAsync(
            It.IsAny<Func<PublicationState, IQuoteTransaction, Task<AccessResult<ApplicationSummary>>>>(), default))
            .Returns((Func<PublicationState, IQuoteTransaction, Task<AccessResult<ApplicationSummary>>> run,
                CancellationToken _) => run(fixture.Snapshot, fixture.Transaction.Object));
    }

    private async Task<QuoteRow> SeedJointQuoteAsync()
    {
        fixture.AllowCustomer(Staff, Customer, 35);
        fixture.AllowCustomer(Staff, Other, 35);
        fixture.ReturnRates(1m);
        await fixture.Price(Full with { SecondLife = new(false, CustomerReference: Other) });
        var row = fixture.Saved!;
        QuoteActionRow Action(QuoteStatus status, string? reference) => new(row.QuoteId, (int)status, reference,
            Now.AddDays(-50), row.ChangedBy);
        var saved = new StoredQuote(row, fixture.Covers, fixture.Lines, Now.AddDays(-60), Now.AddDays(-30),
            null, (int)QuoteRelation.Root, [Action(QuoteStatus.Accepted, null), Action(QuoteStatus.Converted, Reference)]);
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(Staff)).ReturnsAsync([saved]);
        fixture.Transaction.Setup(t => t.FetchApplicationDraftAsync(row.QuoteId)).ReturnsAsync((ApplicationDraftRow?)null);
        return row;
    }

    private void Publish(Guid product, string status, params Guid[] forms)
    {
        var rules = forms.Select(id => new RuleVersionRow(id, Guid.NewGuid(), [], "staff", DateTime.UnixEpoch)).ToArray();
        var versions = forms.Distinct().Select(id => new QuestionnaireRow(product, id, [], "staff", DateTime.UnixEpoch));
        var rows = rules.Select(r => new QuestionnairePublicationRow(Guid.NewGuid(), r.QuestionnaireVersionId,
            r.RuleVersionId, status, "maker", "staff", "checker", 1, null, "staff", DateTime.UnixEpoch));
        fixture.Transaction.Setup(t => t.FetchQuestionnairePublicationsAsync()).ReturnsAsync(
            new QuestionnairePublicationState(fixture.Snapshot.Access, rows.ToArray(), versions.ToArray(), rules));
    }

    [Fact]
    public async Task ReopeningConvertedQuotePreservesBothLivesAndInitialExpiry()
    {
        var row = await SeedJointQuoteAsync();
        Publish(row.ProductVersionId, "Published", questionnaire, questionnaire);
        var expires = Now.AddDays(7);
        fixture.Transaction.Setup(t => t.SaveApplicationDraftAsync(row.QuoteId, Reference, questionnaire,
            expires, row.ChangedBy)).Returns(Task.CompletedTask);
        var opened = await service.OpenApplicationAsync(fixture.Actor, Reference, default);
        Assert.Equal(AccessOutcome.Allowed, opened.Outcome);
        Assert.Equal([Customer, Other], opened.Data!.CustomerReferences);
        Assert.Equal(row.AnnualGbp, opened.Data.AnnualGbp);
        Assert.Equal(row.Reference, opened.Data.QuoteReference);
        Assert.Equal(Full.LifeCoverGbp, opened.Data.LifeCoverGbp);
        Assert.Equal(expires, opened.Data.ExpiresAt);

        fixture.Transaction.Setup(t => t.FetchApplicationDraftAsync(row.QuoteId))
            .ReturnsAsync(new ApplicationDraftRow(row.QuoteId, Reference, questionnaire, expires, row.ChangedBy, Now));
        clock.Setup(c => c.GetUtcNow()).Returns(expires.AddDays(1));
        var resumed = await service.OpenApplicationAsync(fixture.Actor, Reference, default);
        Assert.Equal(expires, resumed.Data!.ExpiresAt);
        fixture.Transaction.Verify(t => t.FetchQuestionnairePublicationsAsync(), Times.Once);
        fixture.Transaction.Verify(t => t.SaveApplicationDraftAsync(row.QuoteId, Reference, questionnaire,
            expires, row.ChangedBy), Times.Once);
    }

    [Fact]
    public async Task RejectsWrongProductPendingAndAmbiguousQuestionnaires()
    {
        var row = await SeedJointQuoteAsync();
        Publish(Guid.NewGuid(), "Published", questionnaire);
        Assert.Equal(AccessOutcome.Conflict, (await service.OpenApplicationAsync(fixture.Actor, Reference, default)).Outcome);
        Publish(row.ProductVersionId, "Pending", questionnaire);
        Assert.Equal(AccessOutcome.Conflict, (await service.OpenApplicationAsync(fixture.Actor, Reference, default)).Outcome);
        Publish(row.ProductVersionId, "Published", questionnaire, Guid.NewGuid());
        Assert.Equal(AccessOutcome.Conflict, (await service.OpenApplicationAsync(fixture.Actor, Reference, default)).Outcome);
    }

    [Fact]
    public async Task RechecksAccessBeforeLookingUpAnyDraft()
    {
        var row = await SeedJointQuoteAsync();
        fixture.Transaction.Setup(t => t.FetchCustomerAsync(Staff, Other)).ReturnsAsync((CustomerRecord?)null);
        Assert.Equal(AccessOutcome.Missing, (await service.OpenApplicationAsync(fixture.Actor, Reference, default)).Outcome);
        fixture.Snapshot.Access.Roles[0] = fixture.Snapshot.Access.Roles[0] with { Permissions = [Calculate, "customers.fetch"] };
        Assert.Equal(AccessOutcome.Forbidden, (await service.OpenApplicationAsync(fixture.Actor, Reference, default)).Outcome);
        fixture.Transaction.Verify(t => t.FetchApplicationDraftAsync(row.QuoteId), Times.Never);
    }

    [Fact]
    public async Task RejectsInvalidReferenceAndCancellation()
    {
        var result = await service.OpenApplicationAsync(fixture.Actor, "APP-bad", default);
        Assert.Equal(AccessOutcome.Invalid, result.Outcome);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.OpenApplicationAsync(fixture.Actor, Reference, new CancellationToken(true)));
        fixture.Repository.VerifyNoOtherCalls();
    }

    [Fact]
    public void ValidityDefaultsToNinetyDaysAndRejectsZero()
    {
        Assert.Equal(Now.AddDays(90), new ApplicationSettings().CalculateExpiry(Now));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ApplicationSettings { ValidityDays = 0 }.Validate(Now));
    }
}
