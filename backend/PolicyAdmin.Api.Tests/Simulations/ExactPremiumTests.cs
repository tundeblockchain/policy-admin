using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Simulations;
using Xunit;
using static PolicyAdmin.Api.Tests.Simulations.SimulationExamples;

namespace PolicyAdmin.Api.Tests.Simulations;

public sealed class ExactPremiumTests
{
    [Fact]
    public void BlocksNonzeroRoundingBeforeMedicalLoading()
    {
        var basis = Basis(1e-28m) with
        {
            Formula = new(Product, Guid.NewGuid(), [new(BenefitCode.Life, 0.1m, 4e28m)])
        };
        var scenario = SingleLife with { Benefits = [Life with { CoverGbp = 15_000m }] };
        var result = new PremiumSimulationService().ComparePremiums(Batch(basis, scenario));
        var proposed = Assert.Single(result.Comparisons).Proposed;
        Assert.Equal(SimulationFailure.AmountOutOfRange, proposed.Failure);
        Assert.Null(proposed.Premium);
    }

    [Fact]
    public void RejectsRoundedIntermediateAmountsAndAllowsExactLimits()
    {
        Assert.Equal(1e-28m, ExactPremiumMath.Multiply(1e-27m, 0.1m));
        Assert.Equal(decimal.MaxValue, ExactPremiumMath.Multiply(decimal.MaxValue, 1m));
        Assert.Throws<OverflowException>(() => ExactPremiumMath.Divide(1.5e-26m, 100m));
        Assert.Throws<OverflowException>(() => ExactPremiumMath.Add(decimal.MaxValue, 0.1m));
        Assert.Equal(1m, ExactPremiumMath.RoundInstalment(12.059999999999999999999999999m,
            12, MidpointRounding.AwayFromZero));
    }
}
