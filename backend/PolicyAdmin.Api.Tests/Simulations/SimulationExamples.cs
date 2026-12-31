using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Rates;
using PolicyAdmin.Service.Simulations;

namespace PolicyAdmin.Api.Tests.Simulations;

internal static class SimulationExamples
{
    public static readonly Guid Product = Guid.NewGuid();
    public static readonly SimulatedBenefit Life = new(BenefitCode.Life, "A", 250_000m);
    public static readonly SimulatedBenefit Illness = new(BenefitCode.CriticalIllnessAccelerated, "B", 50_000m);
    public static readonly PremiumScenario SingleLife = new(Guid.NewGuid(), new(2027, 4, 1),
        new(36, false), null, 25, PaymentFrequency.Monthly, [Life, Illness]);
    public static readonly PremiumFormula Formula = new(Product, Guid.NewGuid(),
        [new(Life.BenefitCode), new(Illness.BenefitCode)]);

    public static SimulationBasis Basis(decimal lifeRate = 0.92m, decimal illnessRate = 2.4m)
    {
        Dictionary<RateKey, decimal> rates = new()
        {
            [new(new(36, false), null, 25, "Life", "A")] = lifeRate,
            [new(new(36, false), null, 25, "CriticalIllnessAccelerated", "B")] = illnessRate
        };
        return new(Formula, new(Product, Guid.NewGuid(), rates));
    }

    public static SimulationBatch Batch(SimulationBasis proposed, params PremiumScenario[] scenarios) =>
        new(Guid.NewGuid(), Product, Basis(), proposed, scenarios);
}
