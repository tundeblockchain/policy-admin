using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Quotations;
using Xunit;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Quotations;

public sealed class QuoteHistoryTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;
    private static readonly CustomerFilter Staff = new(null, null);
    private readonly QuoteFixture fixture = new();
    private readonly QuoteService service;

    public QuoteHistoryTests()
    {
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        service = new(fixture.Repository.Object, new LevelTermService(), new() { ValidityDays = 7 }, clock.Object);
        Task<QuoteHistoryResult> Run(Func<PublicationState, IQuoteTransaction, Task<QuoteHistoryResult>> work,
            CancellationToken _) => work(fixture.Snapshot, fixture.Transaction.Object);

        fixture.Repository.Setup(r => r.ExecuteQuoteChangeAsync(
            It.IsAny<Func<PublicationState, IQuoteTransaction, Task<QuoteHistoryResult>>>(), default))
            .Returns((Func<PublicationState, IQuoteTransaction, Task<QuoteHistoryResult>> work, CancellationToken ct)
                => Run(work, ct));
        fixture.Repository.Setup(r => r.ExecuteQuoteAsync(
            It.IsAny<Func<PublicationState, IQuoteTransaction, Task<QuoteHistoryResult>>>(), default))
            .Returns((Func<PublicationState, IQuoteTransaction, Task<QuoteHistoryResult>> work, CancellationToken ct)
                => Run(work, ct));
    }

    private async Task<StoredQuote> SeedAsync(QuoteRequest request)
    {
        fixture.ReturnRates(1m);
        fixture.AllowCustomer(Staff, Customer, 35);
        await service.CalculateQuoteAsync(fixture.Actor, request, default);
        fixture.Transaction.Setup(t => t.AllocateQuotationNumberAsync()).ReturnsAsync(2L);
        return new(fixture.Saved!, fixture.Covers, fixture.Lines, Now.AddDays(-6), Now.AddDays(1), null, (int)QuoteRelation.Root, []);
    }

    [Theory]
    [InlineData(QuoteCommand.Duplicate, 1)]
    [InlineData(QuoteCommand.Revise, 2)]
    public async Task UnchangedInputsKeepThePriceAndOriginalExpiry(QuoteCommand action, int number)
    {
        var source = await SeedAsync(Quick);
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(Staff)).ReturnsAsync([source]);
        fixture.Snapshot = fixture.Snapshot with { Rates = [] };
        var result = await service.ChangeQuoteAsync(fixture.Actor, source.Quote.Reference, action, Quick, default);
        var revision = Assert.Single(result.Data!);
        Assert.Equal(number, revision.Revision);
        Assert.Equal(source.Quote.Reference, revision.ParentReference);
        Assert.NotEqual(source.Quote.QuoteId, fixture.Saved!.QuoteId);
        Assert.Equal(source.Quote.AnnualGbp, revision.Quote.AnnualGbp);
        Assert.Equal(source.ExpiresAt, revision.ExpiresAt);
        fixture.Transaction.Verify(t => t.SaveRevisionAsync(fixture.Saved.QuoteId, source.Quote.QuoteId,
            It.IsAny<QuoteRelation>(), Now.AddDays(1), source.Quote.ChangedBy), Times.Once);
    }

    [Fact]
    public async Task ChangedBirthDateBlocksConversionAndRequiresNewTerms()
    {
        var source = await SeedAsync(Full);
        var accepted = new QuoteActionRow(source.Quote.QuoteId, (int)QuoteStatus.Accepted, null, Now, "Staff");
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(Staff)).ReturnsAsync([source with { Actions = [accepted] }]);
        fixture.AllowCustomer(Staff, Customer, 36);
        var result = await service.ChangeQuoteAsync(fixture.Actor, source.Quote.Reference, QuoteCommand.Convert, null, default);
        Assert.Equal("InvalidAction", result.Failure);
        var register = await service.FetchQuotesAsync(fixture.Actor, null, default);
        Assert.Equal(QuoteStatus.Expired, Assert.Single(register.Data!).Status);
        fixture.Transaction.Verify(t => t.AllocateApplicationNumberAsync(), Times.Never);
    }

    [Fact]
    public async Task LosingReadAccessConcealsFullQuotesAndRedactsQuickBreakdowns()
    {
        var full = await SeedAsync(Full);
        var quick = await SeedAsync(Quick);
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(Staff)).ReturnsAsync([full, quick]);
        fixture.Snapshot.Access.Roles[0] = new("Staff", [Calculate], 2);
        var register = await service.FetchQuotesAsync(fixture.Actor, null, default);
        var visible = Assert.Single(register.Data!);
        Assert.Equal(quick.Quote.Reference, visible.Quote.Reference);
        Assert.Null(visible.Quote.Breakdown);
        var comparison = await service.FetchQuotesAsync(fixture.Actor, [full.Quote.Reference, quick.Quote.Reference], default);
        Assert.Equal("InvalidSelection", comparison.Failure);
        Assert.Null(comparison.Data);
    }

    [Fact]
    public async Task BrokerageWideAccessCannotReviseIntoAnotherAssigneesCustomer()
    {
        const string brokerage = "test-brokerage";
        var source = await SeedAsync(Quick);
        var owner = source.Quote with { BrokerageId = brokerage, AssignedSubject = "original-broker" };
        var viewer = new QuoteFixture(brokerage, [Calculate, "customers.fetch", "brokerage.viewAll"]);
        fixture.Snapshot = viewer.Snapshot;
        var wide = new CustomerFilter(brokerage, null);
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(wide)).ReturnsAsync([source with { Quote = owner }]);
        fixture.AllowCustomer(wide, Customer, 35);
        fixture.Transaction.Setup(t => t.FetchCustomerAsync(new CustomerFilter(brokerage, owner.AssignedSubject), Customer))
            .ReturnsAsync((CustomerRecord?)null);

        var result = await service.ChangeQuoteAsync(viewer.Actor, owner.Reference, QuoteCommand.Revise, Full, default);
        Assert.Equal(AccessOutcome.Missing, result.Outcome);
        fixture.Transaction.Verify(t => t.AllocateQuotationNumberAsync(), Times.Once);
    }

    [Fact]
    public async Task CustomerFilterIncludesSecondLifeAndSkipsUnrelatedCustomerLookups()
    {
        var source = await SeedAsync(Full);
        var joint = source.Quote with { SecondCustomerReference = Other, SecondBirthDate = source.Quote.FirstBirthDate,
            SecondSmoker = false };
        var unrelated = source.Quote with { QuoteId = Guid.NewGuid(), FirstCustomerReference = "CUS-999999" };
        fixture.AllowCustomer(Staff, Other, 35);
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(Staff))
            .ReturnsAsync([source with { Quote = joint }, source with { Quote = unrelated }]);
        var result = await service.FetchQuotesAsync(fixture.Actor, null, default, Other);
        Assert.Equal(Other, Assert.Single(result.Data!).Input.SecondLife!.CustomerReference);
        fixture.Snapshot.Access.Roles[0] = new("Staff", [Calculate], 2);
        var denied = await service.FetchQuotesAsync(fixture.Actor, null, default, Other);
        Assert.Equal(AccessOutcome.Forbidden, denied.Outcome);
    }

    [Fact]
    public async Task ExpiredRepriceUsesConfiguredPeriodAndCurrentRates()
    {
        var source = await SeedAsync(Quick);
        fixture.Transaction.Setup(t => t.FetchQuotesAsync(Staff)).ReturnsAsync([source with { ExpiresAt = Now }]);
        fixture.ReturnRates(2m);
        var result = await service.ChangeQuoteAsync(fixture.Actor, source.Quote.Reference, QuoteCommand.Reprice, null, default);
        var revision = Assert.Single(result.Data!);
        Assert.Equal(500m, revision.Quote.AnnualGbp);
        Assert.Equal(Now.AddDays(7), revision.ExpiresAt);
        Assert.Equal(2, revision.Revision);
        Assert.Equal(QuoteStatus.Calculated, revision.Status);
    }
}
