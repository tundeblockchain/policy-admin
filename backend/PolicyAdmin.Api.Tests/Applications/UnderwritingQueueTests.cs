using System.Text.Json;
using Moq;
using PolicyAdmin.Api.Tests.Quotations;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Underwriting;
using Xunit;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed partial class UnderwritingQueueTests
{
    private static readonly string[] Grants =
        [Calculate, "customers.fetch", "medical.fetch", AccessPolicy.ApplicationsManage, AccessPolicy.UnderwritingManage];
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch.AddDays(100);
    private static readonly CustomerFilter Scope = new(null, null);
    private readonly QuoteFixture fixture = new(grants: Grants);
    private readonly ApplicationService service;

    public UnderwritingQueueTests()
    {
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        service = new(fixture.Repository.Object, new(), clock.Object);
        fixture.Repository.Setup(r => r.ExecuteQuoteAsync(
            It.IsAny<Func<PublicationState, IQuoteTransaction, Task<AccessResult<UnderwritingQueue>>>>(), default))
            .Returns((Func<PublicationState, IQuoteTransaction, Task<AccessResult<UnderwritingQueue>>> run,
                CancellationToken _) => run(fixture.Snapshot, fixture.Transaction.Object));
    }

    [Fact]
    public async Task DeniesBrokerAndRevokedManagerBeforeFetchingReferences()
    {
        var broker = new QuoteFixture("agency", Grants);
        Assert.Equal(AccessOutcome.Forbidden, (await service.FetchUnderwritingQueueAsync(broker.Actor, new(), default)).Outcome);
        fixture.Snapshot = fixture.Snapshot with
        {
            Access = fixture.Snapshot.Access with
            {
                Roles = [new("Staff", [.. Grants.Except([AccessPolicy.UnderwritingManage])], 2)]
            }
        };
        Assert.Equal(AccessOutcome.Forbidden, (await service.FetchUnderwritingQueueAsync(fixture.Actor, new(), default)).Outcome);
        fixture.Transaction.Verify(t => t.FetchQuotesAsync(It.IsAny<CustomerFilter>()), Times.Never);
    }

    [Fact]
    public async Task OnlyCurrentSubmissionsAppearWithoutAnswersOrReasons()
    {
        const string application = "APP-000001";
        fixture.AllowCustomer(Scope, Customer, 35);
        fixture.AllowCustomer(Scope, Other, 35);
        fixture.ReturnRates(1m);
        await fixture.Price(Full with { SecondLife = new(false, CustomerReference: Other) });
        var quote = fixture.Saved!;
        var id = quote.QuoteId;
        var conversion = new QuoteActionRow(id, (int)QuoteStatus.Converted, application, Now, "staff");
        var stored = new StoredQuote(quote, fixture.Covers, fixture.Lines, Now, null, null, null, [conversion]);
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(Scope)).ReturnsAsync([stored]);
        fixture.Transaction.Setup(t => t.FetchApplicationDraftAsync(id))
            .ReturnsAsync(new ApplicationDraftRow(id, application, Guid.NewGuid(), Now.AddDays(1), "staff", Now));
        var life = new ApplicationLifeRow((int)LifePosition.First, [new("travel", 0, ["Hidden answer"])],
            true, true, Guid.NewGuid(), (int)AssessmentOutcome.Referred, (int)AssessmentDisposition.ManualReview, []);
        var second = life with { Life = (int)LifePosition.Second };
        var submission = new ApplicationRevisionRow(1, Guid.NewGuid(), [life, second], "staff", Now);
        var amendment = submission with { Revision = 2, SubmissionId = null };
        fixture.Transaction.SetupSequence(t => t.FetchApplicationRevisionsAsync(id))
            .ReturnsAsync([submission]).ReturnsAsync([submission, amendment]);
        var evidence = new UnderwritingActionRow(1, submission.SubmissionId!.Value, (int)UnderwritingOperation.Request,
            life.Life, null, (int)EvidenceCategory.MedicalReport, DateOnly.FromDateTime(Now.AddDays(-1).UtcDateTime),
            null, "Hidden reason", null, null, "staff", Now, []);
        fixture.Transaction.Setup(t => t.FetchUnderwritingActionsAsync(id)).ReturnsAsync([evidence]);

        var initial = (await service.FetchUnderwritingQueueAsync(fixture.Actor, new(), default)).Data!;
        var item = Assert.Single(initial.Items);
        Assert.Equal(application, item.ApplicationReference);
        Assert.Equal(quote.Reference, item.QuoteReference);
        Assert.True(item.Review);
        Assert.Equal(1, item.OverdueCount);
        Assert.DoesNotContain("Hidden", JsonSerializer.Serialize(initial));
        Assert.Empty((await service.FetchUnderwritingQueueAsync(fixture.Actor, new(), default)).Data!.Items);
        fixture.Transaction.Setup(t => t.FetchCustomerAsync(Scope, Other)).ReturnsAsync((CustomerRecord?)null);
        Assert.Empty((await service.FetchUnderwritingQueueAsync(fixture.Actor, new(), default)).Data!.Items);
        fixture.Transaction.Verify(t => t.FetchApplicationRevisionsAsync(id), Times.Exactly(2));
    }
}
