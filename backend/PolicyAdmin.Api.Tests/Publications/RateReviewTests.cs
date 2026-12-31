using System.Data;
using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Publications;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class RateReviewTests
{
    private static readonly AccessActor Viewer = new(Checker, new("Admin", ["Office"], Grants, null));
    private static readonly PublicationRow Request = Pending with { RateVersionId = Rate.RateVersionId };
    private static readonly PublicationRate Row = new(35, false, 37, true, 20, "Life", "A", 1.251m, 1m);
    private readonly Mock<IPublicationRepository> publications = new(MockBehavior.Strict);
    private readonly Mock<IRateReviewRepository> rows = new(MockBehavior.Strict);

    private RateReviewService Service(PublicationState state)
    {
        publications.Setup(r => r.FetchPublicationStateAsync(default)).ReturnsAsync(state);
        var demo = new DemoApprovals { People = { [Checker] = new(null, null) } };
        return new(publications.Object, rows.Object, demo);
    }

    [Fact]
    public async Task FilterUsingLatestEarlierPublishedVersionForTheSameProduct()
    {
        var previous = Rate with { RateVersionId = Guid.NewGuid(), EffectiveFrom = Start.AddDays(-2), Status = "Published" };
        var later = previous with { RateVersionId = Guid.NewGuid(), EffectiveFrom = Start.AddDays(-1) };
        var state = State() with
        {
            Rows = [Request],
            Rates = [Rate, previous, later with { ProductVersionId = Guid.NewGuid() },
                later with { Status = "Draft" }, later with { EffectiveFrom = Start.AddDays(1) },
                previous with { RateVersionId = Guid.NewGuid(), EffectiveFrom = Start.AddYears(-1) }]
        };
        PublicationRateFilter filter = new(37, true, 20, "Life", "A");
        PublicationRateQuery query = new(Rate.RateVersionId, previous.RateVersionId, filter, 1, 1);
        rows.Setup(r => r.FetchPublicationRatesAsync(query, default)).ReturnsAsync(new PublicationRateRows(2, [Row]));
        var result = await Service(state).FetchRatePageAsync(Viewer, Request.Id, filter, 2, 1, default);
        Assert.Equal(Allowed, result.Outcome);
        Assert.Equal(previous.RateVersionId, result.Data!.PreviousRateVersionId);
        Assert.Equal("25.10", Assert.Single(result.Data.Items).PercentageChange);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(1, 201)]
    [InlineData(int.MaxValue, 200)]
    public async Task RejectInvalidPageBeforeLookup(int page, int size)
    {
        var result = await Service(State()).FetchRatePageAsync(Viewer, Request.Id, new(), page, size, default);
        Assert.Equal(Invalid, result.Outcome);
        publications.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DenyUnlinkedVersionsBrokersAndRevokedPermissions()
    {
        var service = Service(State());
        var broker = Viewer with { Profile = new("Dealer", ["Broker"], Grants, "Firm") };
        Assert.Equal(Forbidden, (await service.ExportRatesAsync(broker, Request.Id, new(), default)).Outcome);
        Assert.Equal(Missing, (await service.ExportRatesAsync(Viewer, Request.Id, new(), default)).Outcome);
        var revoked = Service(State(["approvals.fetch"]) with { Rows = [Request] });
        Assert.Equal(Forbidden, (await revoked.ExportRatesAsync(Viewer, Request.Id, new(), default)).Outcome);
        rows.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExportPinsVersionsAndNeverSucceedsAfterAnIncompleteRead(bool complete)
    {
        var service = Service(State(["approvals.fetch", "rates.manage"]) with { Rows = [Request] });
        const int batch = 25_000;
        PublicationRateQuery first = new(Rate.RateVersionId, null, new(), 0, batch);
        rows.Setup(r => r.FetchPublicationRatesAsync(first, default))
            .ReturnsAsync(new PublicationRateRows(batch + 1, Enumerable.Repeat(Row, batch).ToArray()));
        var next = first with { Skip = batch };
        rows.Setup(r => r.FetchPublicationRatesAsync(next, default))
            .ReturnsAsync(new PublicationRateRows(batch + 1, complete ? [Row] : []));
        var result = await service.ExportRatesAsync(Viewer, Request.Id, new(), default);
        var count = 0;
        async Task ReadAsync()
        {
            await foreach (var row in result.Data!)
                count++;
        }
        if (complete)
            await ReadAsync();
        else
            await Assert.ThrowsAsync<DataException>(ReadAsync);
        Assert.Equal(complete ? batch + 1 : batch, count);
    }

    [Fact]
    public async Task RejectExportAfterSuccessorBecomesComparisonBaseline()
    {
        var previous = Rate with { RateVersionId = Guid.NewGuid(), Status = "Published", EffectiveFrom = Start.AddDays(-2) };
        var successor = previous with { RateVersionId = Guid.NewGuid(), EffectiveFrom = Start.AddDays(-1) };
        var state = State() with { Rows = [Request], Rates = [previous, Rate] };
        var query = new PublicationRateQuery(Rate.RateVersionId, previous.RateVersionId, new(), 0, 50);
        rows.Setup(r => r.FetchPublicationRatesAsync(query, default)).ReturnsAsync(new PublicationRateRows(1, [Row]));
        var page = await Service(state).FetchRatePageAsync(Viewer, Request.Id, new(), 1, 50, default);
        var changed = Service(state with { Rates = [previous, successor, Rate] });
        var export = await changed.ExportRatesAsync(Viewer, Request.Id, new(), default, page.Data!.PreviousRateVersionId);
        Assert.Equal(Conflict, export.Outcome);
        Assert.Equal(Conflict, (await changed.ExportRatesAsync(Viewer, Request.Id, new(), default, Guid.Empty)).Outcome);
    }

    [Fact]
    public void RoundPercentagesOnlyForDisplayWithoutArithmeticOverflow()
    {
        const decimal smallest = 0.0000000000000000000000000001m;
        Assert.Equal("0.0000000000000000000000000001", RateComparison.FromRow(Row with { AnnualRate = smallest }).AnnualRate);
        Assert.Null(RateComparison.CalculatePercentageChange(1m, null));
        Assert.Null(RateComparison.CalculatePercentageChange(1m, 0m));
        Assert.Equal("-100.00", RateComparison.CalculatePercentageChange(smallest, decimal.MaxValue));
        Assert.Equal("-33.33", RateComparison.CalculatePercentageChange(2m, 3m));
        Assert.Equal("0.00", RateComparison.CalculatePercentageChange(0.99995m, 1m));
        Assert.Equal("0.02", RateComparison.CalculatePercentageChange(1.00015m, 1m));
        Assert.Equal("79228162514264337593543950334999999999999999999999999999900.00",
            RateComparison.CalculatePercentageChange(decimal.MaxValue, smallest));
    }
}
