using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Publications;
using PolicyAdmin.Service.Quotations;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;
using static PolicyAdmin.Service.Quotations.QuotePricingConfiguration;

namespace PolicyAdmin.Api.Tests.Quotations;

public sealed class QuotePricingConfigurationTests
{
    private static readonly QuoteConfiguration Published = new(Product with { Status = "Published" },
        Rate with { Status = "Published" });

    private static FormulaPeriod Formula(DateOnly start, DateOnly? end = null) =>
        new(new FormulaVersion(Guid.NewGuid(), Product.ProductVersionId, 0m, 0m,
            "AwayFromZero", [], "maker@example.test", DateTime.UnixEpoch), start, end, "Published");

    [Fact]
    public async Task ProposedStartSelectsTheSuccessorOnItsFirstDayWithoutChangingTheProductOrRates()
    {
        var repository = new Mock<IPublicationRepository>();
        repository.Setup(r => r.FetchPublicationStateAsync(default)).ReturnsAsync(State() with
        {
            Products = [Published.Product], Rates = [Published.Rate]
        });
        var selector = new QuoteConfigurationService(repository.Object, new LevelTermService());
        var boundary = Start.AddMonths(1);
        var first = Formula(Start, boundary);
        var next = Formula(boundary);

        foreach (var (date, expected) in new[] { (boundary.AddDays(-1), first), (boundary, next) })
        {
            var selected = await selector.SelectQuoteConfigurationAsync(date, VersionUse.NewOrRecalculated,
                null, default);
            var pricing = SelectForNewQuote(selected, [next, first], date);
            Assert.NotNull(pricing);
            Assert.Equal(Published.Product.ProductVersionId, pricing.Product.ProductVersionId);
            Assert.Equal(Published.Rate.RateVersionId, pricing.Rate.RateVersionId);
            Assert.Equal(expected.Formula.FormulaVersionId, pricing.Formula.FormulaVersionId);
        }
    }

    [Fact]
    public void FormulaMustFitTheEntireProductWindow()
    {
        var end = Start.AddMonths(1);
        var bounded = new QuoteConfiguration(Published.Product with { EffectiveTo = end },
            Published.Rate with { EffectiveTo = end });
        Assert.Null(SelectForNewQuote(bounded, [Formula(Start)], Start));
        Assert.Null(SelectForNewQuote(bounded, [Formula(Start, end.AddDays(1))], Start));
        Assert.Null(SelectForNewQuote(bounded, [Formula(Start.AddDays(-1), end)], Start));
        Assert.NotNull(SelectForNewQuote(bounded, [Formula(Start, end)], Start));
    }

    [Fact]
    public void MissingAmbiguousOrUnpublishedVersionsBlockPricing()
    {
        var formula = Formula(Start);
        Assert.Null(SelectForNewQuote(null, [formula], Start));
        Assert.Null(SelectForNewQuote(Published, [], Start));
        Assert.Null(SelectForNewQuote(Published, [formula, Formula(Start)], Start));
        Assert.Null(SelectForNewQuote(Published, [formula with { Status = "Draft" }], Start));
        Assert.Null(SelectForNewQuote(Published with { Product = Product }, [formula], Start));
        Assert.Null(SelectForNewQuote(Published with { Rate = Rate }, [formula], Start));
    }

    [Fact]
    public void MismatchedProductsAndInactiveRatesBlockPricing()
    {
        var formula = Formula(Start);
        var unrelated = Guid.NewGuid();
        var otherFormula = formula with { Formula = formula.Formula with { ProductVersionId = unrelated } };
        Assert.Null(SelectForNewQuote(Published, [otherFormula], Start));
        var rate = Published.Rate;
        var boundary = Start.AddDays(1);
        Assert.Null(SelectForNewQuote(Published with { Rate = rate with { ProductVersionId = unrelated } },
            [formula], Start));
        Assert.Null(SelectForNewQuote(Published with { Rate = rate with { EffectiveFrom = boundary } },
            [formula], Start));
        Assert.Null(SelectForNewQuote(Published with { Rate = rate with { EffectiveTo = boundary } },
            [formula], boundary));
    }
}
