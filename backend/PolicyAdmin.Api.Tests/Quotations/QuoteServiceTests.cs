using Moq;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Quotations;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Quotations;

public sealed class QuoteServiceTests
{
    [Fact]
    public async Task CancelBeforeAllocatingAReference()
    {
        var fixture = new QuoteFixture();
        var service = new QuoteService(fixture.Repository.Object, new LevelTermService());
        using var cancellation = new CancellationTokenSource();
        fixture.Transaction.Setup(t => t.FetchRatesAsync(Rate.RateVersionId, It.IsAny<SimulationKey[]>()))
            .Callback(() => cancellation.Cancel())
            .ReturnsAsync([new SimulationRate(1m)]);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.CalculateQuoteAsync(fixture.Actor, Quick, cancellation.Token));
        fixture.Transaction.Verify(t => t.AllocateQuotationNumberAsync(), Times.Never);
    }

    [Fact]
    public async Task HonourExplicitZeroRatePolicy()
    {
        var fixture = new QuoteFixture();
        fixture.ReturnRates(0m);
        Assert.Equal("InvalidRate", (await fixture.Price(Quick)).Failure);
        Assert.Null(fixture.Saved);
        fixture.Snapshot.Products[0] = fixture.Snapshot.Products[0] with { AllowZeroRates = true };
        Assert.Equal(0m, (await fixture.Price(Quick)).Data!.AnnualGbp);
    }

    [Fact]
    public async Task PriceEachBenefitFromItsOwnBandAndRetainThePublishedVersions()
    {
        var fixture = new QuoteFixture();
        fixture.ReturnRates(0.92m, 2.40m);
        var result = await fixture.Price(Quick with
        {
            CriticalIllness = "CriticalIllnessAccelerated", CriticalIllnessGbp = 50_000m
        });
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        Assert.Equal("QUO-000001", result.Data!.Reference);
        Assert.Equal(350m, result.Data.AnnualGbp);
        Assert.Equal(29.17m, result.Data.RegularInstalmentGbp);
        Assert.Equal(29.13m, result.Data.LastInstalmentGbp);
        Assert.Equal(["B", "A"], result.Data.Breakdown!.Benefits.Select(b => b.CoverBand));
        Assert.Equal([230m, 120m], fixture.Lines.Select(b => b.BaseGbp));
        Assert.Equal(Product.ProductVersionId, fixture.Saved!.ProductVersionId);
        Assert.Equal(Rate.RateVersionId, fixture.Saved.RateVersionId);
        Assert.Equal(fixture.Snapshot.Formulas.Single().FormulaVersionId, fixture.Saved.FormulaVersionId);
        Assert.Null(fixture.Saved.FirstCustomerReference);
    }

    [Fact]
    public async Task BirthdayTomorrowUsesYoungerAgeWithoutRevealingTheBreakdown()
    {
        var fixture = new QuoteFixture(grants: [Calculate]);
        fixture.Transaction.Setup(t => t.FetchRatesAsync(Rate.RateVersionId,
            It.Is<SimulationKey[]>(keys => keys.Single().FirstAge == 34))).ReturnsAsync([new SimulationRate(1m)]);
        var result = await fixture.Price(Quick with { FirstLife = new(false, Start.AddYears(-35).AddDays(1)) });
        Assert.Equal(250m, result.Data!.AnnualGbp);
        Assert.Null(result.Data.Breakdown);
        Assert.Single(fixture.Lines);
    }

    [Fact]
    public async Task BlockUnconfiguredBandsAndUnavailablePublicationsBeforeRateLookup()
    {
        var fixture = new QuoteFixture();
        var snapshot = fixture.Snapshot;
        fixture.Snapshot = snapshot with { Products = [snapshot.Products.Single() with { BandUpperLimitsGbp = [] }] };
        Assert.Equal("MissingCoverBands", (await fixture.Price(Quick)).Failure);
        fixture.Snapshot = snapshot with { FormulaRows = [] };
        Assert.Equal("MissingConfiguration", (await fixture.Price(Quick)).Failure);
        fixture.Snapshot = snapshot with { Rates = [] };
        Assert.Equal("MissingConfiguration", (await fixture.Price(Quick)).Failure);
        fixture.Transaction.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RejectMissingJointRatesOrIneligibleSecondLifeWithoutWriting()
    {
        var fixture = new QuoteFixture();
        var joint = Quick with { SecondLife = new QuoteLife(true, Start.AddYears(-65)) };
        Assert.Equal("SecondExpiryAge", (await fixture.Price(joint with { TermYears = 21 })).Failure);
        fixture.ReturnRates([null]);
        Assert.Equal("MissingJointRate", (await fixture.Price(joint)).Failure);
        Assert.Null(fixture.Saved);
    }

    [Fact]
    public async Task RejectInvalidInputBeforeOpeningDatabaseTransaction()
    {
        var fixture = new QuoteFixture();
        foreach (var request in new[]
        {
            Quick with { FirstLife = Full.FirstLife }, Full with { FirstLife = Quick.FirstLife },
            Full with { SecondLife = Full.FirstLife }, Quick with { Frequency = "Weekly" },
            Quick with { CriticalIllness = "Life" }, Quick with { FirstLife = new QuoteLife(true) }
        })
            Assert.Equal(AccessOutcome.Invalid, (await fixture.Price(request)).Outcome);
        fixture.Repository.VerifyNoOtherCalls();
    }

    [Fact]
    public void RejectMissingOrUnorderedLimitsAndCheckInclusiveUpperBoundary()
    {
        var draft = ProductDraft.CreateDefaults() with
        {
            EffectiveFrom = Start, CoverBands = ["A", "B", "C"], AllowAccelerated = false, AllowAdditional = false
        };
        Assert.False(draft.IsValid());
        Assert.False((draft with { BandUpperLimitsGbp = [50_000m, 50_000m] }).IsValid());
        Assert.False((draft with { BandUpperLimitsGbp = [50_000m, 10_000m] }).IsValid());
        Assert.False((draft with { BandUpperLimitsGbp = [50_000.001m, 100_000m] }).IsValid());
        decimal[] limits = [50_000m, 100_000m];
        Assert.True((draft with { BandUpperLimitsGbp = limits }).IsValid());
        Assert.Equal("A", CoverBandSelection.SelectBand(draft.CoverBands, limits, 50_000m));
        Assert.Equal("B", CoverBandSelection.SelectBand(draft.CoverBands, limits, 50_000.01m));
        Assert.Equal("C", CoverBandSelection.SelectBand(draft.CoverBands, limits, 100_000.01m));
    }
}
