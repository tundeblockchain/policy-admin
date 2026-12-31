using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Publications;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class PublicationTimelineTests
{
    private static readonly ProductVersion OldProduct = Product with
    {
        ProductVersionId = Guid.NewGuid(), EffectiveFrom = Start.AddYears(-1), Status = "Published"
    };
    private static readonly RateVersionSummary OldRate = Rate with
    {
        ProductVersionId = OldProduct.ProductVersionId, RateVersionId = Guid.NewGuid(),
        EffectiveFrom = OldProduct.EffectiveFrom, Status = "Published"
    };
    private static readonly PublicationRow First = Pending with
    {
        Id = Guid.NewGuid(), ProductVersionId = OldProduct.ProductVersionId, Status = "Published"
    };
    private static readonly PublicationRow Second = First with
    {
        Id = Guid.NewGuid(), RateVersionId = OldRate.RateVersionId
    };

    [Fact]
    public void CloseBothOpenPeriodsInOneDecision()
    {
        var state = State() with
        {
            Products = [OldProduct, Product], Rates = [OldRate, Rate], Rows = [Pending, First, Second]
        };
        var result = Workflow().Change(state, Checker, Pending.Id, "approve", new(Revision));
        Assert.Equal(Allowed, result.Outcome);
        Assert.Equal("Published", result.Write!.Status);
        Assert.Equal([new PublicationClosure(First.Id, Revision, Start), new(Second.Id, Revision, Start)],
            result.Predecessors!);
    }

    [Fact]
    public void RejectFiniteOverlapSameStartAndAmbiguousHistory()
    {
        AccessOutcome Approve(ProductVersion previous, PublicationRow[] rows) =>
            Workflow().Change(State() with { Products = [Product, previous], Rows = rows },
                Checker, Pending.Id, "approve", new(Revision)).Outcome;
        Assert.Equal(Conflict, Approve(OldProduct with { EffectiveTo = Start.AddDays(1) }, [Pending, First]));
        Assert.Equal(Conflict, Approve(OldProduct with { EffectiveFrom = Start }, [Pending, First]));
        Assert.Equal(Conflict, Approve(OldProduct, [Pending]));
        Assert.Equal(Allowed, Approve(OldProduct with { EffectiveTo = Start }, [Pending, First]));
    }

    [Fact]
    public void SupersedeOnlyRatesOfSameProduct()
    {
        var product = Product with { Status = "Published" };
        var previous = OldRate with { ProductVersionId = product.ProductVersionId, EffectiveFrom = Start };
        var successor = Rate with { EffectiveFrom = Start.AddMonths(1) };
        var state = State() with
        {
            Products = [product], Rates = [previous, successor, OldRate],
            Rows = [Pending with { RateVersionId = successor.RateVersionId },
                Second with { ProductVersionId = product.ProductVersionId }]
        };
        var result = Workflow().Change(state, Checker, Pending.Id, "approve", new(Revision));
        Assert.Equal(Allowed, result.Outcome);
        Assert.Equal(new PublicationClosure(Second.Id, Revision, successor.EffectiveFrom),
            Assert.Single(result.Predecessors!));
    }

    [Fact]
    public async Task NewQuotesNeedBothPublishedVersionsAndRetainedTermsStayFixed()
    {
        var next = Product with { Status = "Published" };
        var current = Rate with { Status = "Published" };
        var state = State() with
        {
            Products = [OldProduct with { EffectiveTo = Start }, next],
            Rates = [OldRate with { EffectiveTo = Start }, current]
        };
        var repository = new Mock<IPublicationRepository>();
        repository.Setup(r => r.FetchPublicationStateAsync(default)).ReturnsAsync(() => state);
        var service = new QuoteConfigurationService(repository.Object, new LevelTermService());
        Task<QuoteConfiguration?> Select(DateOnly date) =>
            service.SelectQuoteConfigurationAsync(date, VersionUse.NewOrRecalculated, null, default);

        var retained = await Select(Start.AddDays(-1));
        Assert.Equal(OldRate.RateVersionId, retained!.Rate.RateVersionId);
        Assert.Equal(current.RateVersionId, (await Select(Start))!.Rate.RateVersionId);
        state = state with { Rates = [Rate] };
        Assert.Null(await Select(Start));
        state = state with { Rates = [current, current with { RateVersionId = Guid.NewGuid() }] };
        Assert.Null(await Select(Start));
        state = state with { Products = [Product], Rates = [current] };
        Assert.Null(await Select(Start));
        foreach (var use in new[] { VersionUse.IssuedPolicy, VersionUse.UnchangedValidQuote })
            Assert.Same(retained, await service.SelectQuoteConfigurationAsync(Start, use, retained, default));
    }
}
