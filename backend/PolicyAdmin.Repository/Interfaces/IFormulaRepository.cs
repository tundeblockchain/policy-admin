using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IFormulaRepository
{
    Task<FormulaVersion[]> FetchFormulasAsync(Guid productId, CancellationToken token);
    Task<SimulationHeader[]> FetchBatchesAsync(Guid productId, CancellationToken token);
    Task<SimulationDetail?> FetchSimulationAsync(Guid productId, Guid batchId, CancellationToken token);
    Task<SimulationRate[]> FetchRatesAsync(Guid rateId, SimulationKey[] keys, CancellationToken token);
    Task<FormulaVersion?> SaveFormulaAsync(FormulaVersion formula, Func<AccessSnapshot, string?> authorize,
        CancellationToken token);
    Task<SimulationDetail?> SaveSimulationAsync(SimulationDetail simulation, Func<AccessSnapshot, string?> authorize,
        CancellationToken token);
}
