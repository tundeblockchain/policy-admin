using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Rates;
using PolicyAdmin.Service.Simulations;
using Xunit;
using static PolicyAdmin.Api.Tests.Simulations.SimulationExamples;

namespace PolicyAdmin.Api.Tests.Simulations;

public sealed class PremiumSimulationTests
{
    private readonly PremiumSimulationService service = new();

    [Fact]
    public void ComparesTwoRateVersionsAndReconcilesMonthlyPennies()
    {
        var annual = SingleLife with { ScenarioId = Guid.NewGuid(), Frequency = PaymentFrequency.Annual };
        var batch = Batch(Basis(1m), SingleLife, annual);
        var result = service.ComparePremiums(batch);
        Assert.Null(result.Failure);
        Assert.Equal(batch.BatchId, result.BatchId);
        Assert.Equal(Product, result.ProductVersionId);
        Assert.Equal(2, result.Comparisons.Count);
        var first = result.Comparisons[0];
        Assert.Equal(SingleLife.ScenarioId, first.ScenarioId);
        Assert.Equal(batch.Current.Rates.RateVersionId, first.Current.RateVersionId);
        Assert.Equal(batch.Proposed.Rates.RateVersionId, first.Proposed.RateVersionId);
        Assert.Equal(Formula.FormulaVersionId, first.Proposed.FormulaVersionId);
        var premium = first.Current.Premium!;
        Assert.Equal(230m, premium.Benefits[0].BaseGbp);
        Assert.Equal(120m, premium.Benefits[1].BaseGbp);
        Assert.Equal(350m, premium.AnnualGbp);
        Assert.Equal(29.17m, premium.RegularInstalmentGbp);
        Assert.Equal(29.13m, premium.LastInstalmentGbp);
        Assert.Equal(20m, first.AnnualDifferenceGbp);
        var second = result.Comparisons[1];
        Assert.Equal(annual.ScenarioId, second.ScenarioId);
        Assert.Equal(370m, second.Proposed.Premium!.RegularInstalmentGbp);
        Assert.Equal(370m, second.Proposed.Premium.LastInstalmentGbp);
    }

    [Fact]
    public void RequiresDedicatedJointRateAndCanonicalisesLivesTogether()
    {
        var other = new RateLife(32, true);
        var joint = SingleLife with { SecondLife = other, Benefits = [Life] };
        var candidate = Basis();
        var rates = new Dictionary<RateKey, decimal>(candidate.Rates.AnnualRates)
        {
            [new(other, null, 25, "Life", "A")] = 4m,
            [new(other, SingleLife.FirstLife, 25, "Life", "A")] = 2m
        };
        var batch = Batch(candidate with { Rates = candidate.Rates with { AnnualRates = rates } }, joint);
        var singles = rates.Where(pair => pair.Key.SecondLife is null).ToDictionary();
        batch = batch with { Current = new(Formula, new(Product, Guid.NewGuid(), singles)) };
        var row = Assert.Single(service.ComparePremiums(batch).Comparisons);
        Assert.Equal(SimulationFailure.MissingJointRate, row.Current.Failure);
        Assert.Null(row.Current.Premium);
        Assert.Null(row.AnnualDifferenceGbp);
        Assert.Equal(500m, row.Proposed.Premium!.AnnualGbp);
    }

    [Fact]
    public void AppliesBenefitFactorsBeforeFeesAndMinimums()
    {
        var terms = new BenefitFormula(BenefitCode.Life, 2m, 10m, 5m, 5m, 550m);
        var proposed = Basis() with { Formula = new(Product, Guid.NewGuid(), [terms], 10m, 600m) };
        var batch = Batch(proposed, SingleLife with { Benefits = [Life] });
        var result = Assert.Single(service.ComparePremiums(batch).Comparisons).Proposed.Premium!;
        var benefit = Assert.Single(result.Benefits);
        Assert.Equal(460m, benefit.BaseGbp);
        Assert.Equal(46m, benefit.MedicalLoadingGbp);
        Assert.Equal(23m, benefit.OccupationalLoadingGbp);
        Assert.Equal(16m, benefit.MinimumAdjustmentGbp);
        Assert.Equal(40m, result.PolicyMinimumAdjustmentGbp);
        Assert.Equal(600m, result.AnnualGbp);
    }

    [Theory]
    [InlineData(MidpointRounding.AwayFromZero, 1201, 101)]
    [InlineData(MidpointRounding.ToEven, 1200, 100)]
    public void ConfiguresAnnualAndMonthlyTies(MidpointRounding mode, int annualPence, int regularPence)
    {
        var terms = Formula with { FormulaVersionId = Guid.NewGuid(), Rounding = mode };
        var basis = Basis(0.12005m) with { Formula = terms };
        var scenario = SingleLife with { Benefits = [Life with { CoverGbp = 100_000m }] };
        var annual = Assert.Single(service.ComparePremiums(Batch(basis, scenario)).Comparisons).Proposed;
        Assert.Equal(annualPence / 100m, annual.Premium!.AnnualGbp);
        basis = Basis(0.1206m) with { Formula = terms };
        var monthly = Assert.Single(service.ComparePremiums(Batch(basis, scenario)).Comparisons).Proposed;
        Assert.Equal(regularPence / 100m, monthly.Premium!.RegularInstalmentGbp);
        Assert.Equal(12.06m, monthly.Premium.RegularInstalmentGbp * 11 + monthly.Premium.LastInstalmentGbp);
    }

    [Fact]
    public void DoesNotRoundIntermediateBenefitsOrUseRoundedAnnualForMonthly()
    {
        var basis = Basis(0.04822m, 0.00008m);
        var premium = Assert.Single(service.ComparePremiums(Batch(basis, SingleLife)).Comparisons).Proposed.Premium!;
        Assert.Equal(12.055m, premium.Benefits[0].TotalGbp);
        Assert.Equal(0.004m, premium.Benefits[1].TotalGbp);
        Assert.Equal(12.06m, premium.AnnualGbp);
        Assert.Equal(1m, premium.RegularInstalmentGbp);
        Assert.Equal(1.06m, premium.LastInstalmentGbp);
    }
}
