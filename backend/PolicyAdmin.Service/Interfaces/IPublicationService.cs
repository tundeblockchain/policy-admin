using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Publications;

namespace PolicyAdmin.Service.Interfaces;

public interface IPublicationService
{
    Task<AccessResult<PublicationItem[]>> FetchPublicationsAsync(AccessActor actor, CancellationToken token);
    Task<AccessOutcome> SubmitPublicationAsync(AccessActor actor, PublicationSubmission submission, CancellationToken token);
    Task<AccessOutcome> ChangePublicationAsync(AccessActor actor, Guid id, string action,
        PublicationChange change, CancellationToken token);
}
