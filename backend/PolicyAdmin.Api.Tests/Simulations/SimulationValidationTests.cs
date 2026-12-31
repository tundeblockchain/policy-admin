using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Simulations;
using Xunit;
using static PolicyAdmin.Api.Tests.Simulations.SimulationExamples;

namespace PolicyAdmin.Api.Tests.Simulations;

public sealed class SimulationValidationTests
{
    private readonly PremiumSimulationService service = new();

    [Fact]
    public void MissingCriticalIllnessRateBlocksWholePremiumForThatScenario()
    {
        var basis = Basis();
        var lifeOnly = basis.Rates.AnnualRates.Where(pair => pair.Key.BenefitCode == "Life").ToDictionary();
        var other = SingleLife with { ScenarioId = Guid.NewGuid(), Benefits = [Life] };
        var batch = Batch(basis with { Rates = basis.Rates with { AnnualRates = lifeOnly } }, SingleLife, other);
        var result = service.ComparePremiums(batch);
        Assert.Null(result.Comparisons[0].Proposed.Premium);
        Assert.Equal(SimulationFailure.MissingRate, result.Comparisons[0].Proposed.Failure);
        Assert.Equal(230m, result.Comparisons[1].Proposed.Premium!.AnnualGbp);
    }

    [Fact]
    public void RejectsMissingBenefitFormula()
    {
        var basis = Basis() with { Formula = new(Product, Guid.NewGuid(), [new(BenefitCode.Life)]) };
        var row = Assert.Single(service.ComparePremiums(Batch(basis, SingleLife)).Comparisons);
        Assert.Equal(SimulationFailure.MissingBenefitFormula, row.Proposed.Failure);
        Assert.Null(row.Proposed.Premium);
    }

    [Fact]
    public void RejectsInvalidBatchIdentityAndDuplicateScenarios()
    {
        var duplicate = Batch(Basis(), SingleLife, SingleLife);
        Assert.Equal(SimulationFailure.InvalidBatch, service.ComparePremiums(duplicate).Failure);
        var empty = Batch(Basis(), SingleLife) with { BatchId = Guid.Empty };
        Assert.Equal(SimulationFailure.InvalidBatch, service.ComparePremiums(empty).Failure);
        Assert.Equal(SimulationFailure.InvalidBatch, service.ComparePremiums(Batch(Basis())).Failure);
    }

    [Fact]
    public void RejectsMismatchedRatesAndInvalidFormulaSettings()
    {
        var basis = Basis();
        var mismatch = basis with { Rates = basis.Rates with { ProductVersionId = Guid.NewGuid() } };
        Assert.Equal(SimulationFailure.InvalidFormula, service.ComparePremiums(Batch(mismatch, SingleLife)).Failure);
        PremiumFormula[] invalid =
        [
            Formula with { Rounding = MidpointRounding.ToZero },
            Formula with { AnnualFeeGbp = 0.001m },
            Formula with { MinimumAnnualGbp = -1m },
            Formula with { Benefits = [new(BenefitCode.Life), new(BenefitCode.Life)] },
            Formula with { Benefits = [new(BenefitCode.Life, RateMultiplier: 0m)] },
            Formula with { Benefits = [new(BenefitCode.Life, MedicalLoadingPercent: -1m)] }
        ];
        foreach (var formula in invalid)
        {
            var batch = Batch(basis with { Formula = formula }, SingleLife);
            Assert.Equal(SimulationFailure.InvalidFormula, service.ComparePremiums(batch).Failure);
        }
    }

    [Fact]
    public void BlocksUnpriceableAmountsWithoutReturningPartialPremiums()
    {
        var scenario = SingleLife with { Benefits = [Life] };
        var failureCases = new[]
        {
            (-1m, SimulationFailure.InvalidRate),
            (decimal.MaxValue, SimulationFailure.AmountOutOfRange),
            (0.00024m, SimulationFailure.NegativeLastInstalment)
        };
        foreach (var (rate, failure) in failureCases)
        {
            var row = Assert.Single(service.ComparePremiums(Batch(Basis(rate), scenario)).Comparisons);
            Assert.Equal(failure, row.Proposed.Failure);
            Assert.Null(row.Proposed.Premium);
        }
    }

    [Fact]
    public void RejectsSubPennyCoverAndIncompatibleBenefitCombinations()
    {
        var extra = Illness with { BenefitCode = BenefitCode.CriticalIllnessAdditional };
        SimulatedBenefit[][] invalid = [[Life with { CoverGbp = 10_000.001m }], [Life, Illness, extra], [Life, Life]];
        foreach (var benefits in invalid)
        {
            var batch = Batch(Basis(), SingleLife with { Benefits = benefits });
            var row = Assert.Single(service.ComparePremiums(batch).Comparisons);
            Assert.Equal(SimulationFailure.InvalidScenario, row.Proposed.Failure);
        }
    }

    [Fact]
    public void StopsWhenCancelled()
    {
        var cancelled = new CancellationToken(canceled: true);
        Assert.Throws<OperationCanceledException>(() => service.ComparePremiums(Batch(Basis(), SingleLife), cancelled));
    }
}
