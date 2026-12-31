using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Simulations;

namespace PolicyAdmin.Service.Interfaces;

public interface IFormulaService
{
    Task<AccessResult<FormulaRequest>> FetchDefaultsAsync(AccessActor actor, Guid productId, CancellationToken token);
    Task<AccessResult<FormulaVersion[]>> FetchFormulasAsync(AccessActor actor, Guid productId, CancellationToken token);
    Task<AccessResult<FormulaVersion>> CreateFormulaAsync(AccessActor actor, FormulaRequest input, CancellationToken token);
    Task<AccessResult<SimulationHeader[]>> FetchBatchesAsync(AccessActor actor, Guid productId, CancellationToken token);
    Task<AccessResult<SimulationDetail>> FetchSimulationAsync(AccessActor actor, Guid productId, Guid batchId,
        CancellationToken token);
    Task<AccessResult<SimulationDetail>> SimulatePremiumsAsync(AccessActor actor, SimulationRequest input,
        CancellationToken token);
}
