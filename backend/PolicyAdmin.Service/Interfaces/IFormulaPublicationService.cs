using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Publications;

namespace PolicyAdmin.Service.Interfaces;

public interface IFormulaPublicationService
{
    Task<AccessResult<FormulaPublicationItem[]>> FetchPublicationsAsync(AccessActor actor, CancellationToken token);
    Task<AccessResult<Guid[]>> FetchSimulationEvidenceAsync(AccessActor actor, CancellationToken token);
    Task<AccessOutcome> SubmitPublicationAsync(AccessActor actor, FormulaSubmission submission,
        CancellationToken token);
    Task<AccessOutcome> ChangePublicationAsync(AccessActor actor, Guid id, string action, PublicationChange change,
        CancellationToken token);
}
