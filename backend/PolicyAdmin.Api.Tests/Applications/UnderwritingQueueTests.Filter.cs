using Moq;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Underwriting;
using Xunit;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed partial class UnderwritingQueueTests
{
    [Fact]
    public async Task FilterFindsTheOldestCaseBeyondTheFirstPageAndDoesNotEmitEmptyPages()
    {
        const int conversions = 26;
        fixture.AllowCustomer(Scope, Customer, 35);
        fixture.ReturnRates(1m);
        await fixture.Price(Full);
        var rows = new List<StoredQuote>();
        for (var i = 1; i <= conversions; i++)
        {
            var id = Guid.NewGuid();
            var row = fixture.Saved! with { QuoteId = id, Reference = $"QUO-{i:D6}" };
            var application = $"APP-{i:D6}";
            var action = new QuoteActionRow(id, (int)QuoteStatus.Converted, application, Now, "staff");
            rows.Add(new(row, fixture.Covers.Select(c => c with { ScenarioId = id }).ToArray(),
                fixture.Lines.Select(b => b with { ScenarioId = id }).ToArray(), Now, null, null, null, [action]));
            fixture.Transaction.Setup(t => t.FetchApplicationDraftAsync(id))
                .ReturnsAsync(new ApplicationDraftRow(id, application, Guid.NewGuid(), Now.AddDays(1), "staff", Now));
            var life = new ApplicationLifeRow((int)LifePosition.First, [], true, true, Guid.NewGuid(),
                (int)AssessmentOutcome.Standard, (int)AssessmentDisposition.Recorded, []);
            var submission = Guid.NewGuid();
            fixture.Transaction.Setup(t => t.FetchApplicationRevisionsAsync(id))
                .ReturnsAsync([new ApplicationRevisionRow(1, submission, [life], "staff", Now)]);
            var claim = new UnderwritingActionRow(1, submission, (int)UnderwritingOperation.Claim,
                null, null, null, null, null, null, null, null, "staff", Now, [], fixture.Actor.Subject);
            fixture.Transaction.Setup(t => t.FetchUnderwritingActionsAsync(id))
                .ReturnsAsync(i == 1 ? new[] { claim } : Array.Empty<UnderwritingActionRow>());
        }
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(Scope)).ReturnsAsync(rows.ToArray());
        var page = (await service.FetchUnderwritingQueueAsync(fixture.Actor, new(), default)).Data!;
        Assert.True(page.HasMore);
        var filtered = (await service.FetchUnderwritingQueueAsync(fixture.Actor,
            new(Filter: QueueFilter.Mine), default)).Data!;
        Assert.False(filtered.HasMore);
        Assert.Equal("APP-000001", Assert.Single(filtered.Items).ApplicationReference);
        var unassigned = (await service.FetchUnderwritingQueueAsync(fixture.Actor,
            new(Filter: QueueFilter.Unassigned), default)).Data!;
        Assert.False(unassigned.HasMore);
        Assert.Equal(conversions - 1, unassigned.Items.Length);
        Assert.Equal(AccessOutcome.Invalid, (await service.FetchUnderwritingQueueAsync(fixture.Actor,
            new(Filter: (QueueFilter)0), default)).Outcome);
    }
}
