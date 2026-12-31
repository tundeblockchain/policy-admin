using PolicyAdmin.Service.Simulations;

namespace PolicyAdmin.Service.Interfaces;

internal interface IPremiumSimulationService
{
    SimulationBatchResult ComparePremiums(SimulationBatch batch, CancellationToken token = default);
}
