using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;

namespace PolicyAdmin.Service.Interfaces;

public interface IApplicationService
{
    Task<AccessResult<ApplicationSummary>> OpenApplicationAsync(AccessActor actor, string reference,
        CancellationToken token);
    Task<AccessResult<DisclosureSummary>> ProcessDisclosureAsync(AccessActor actor, string reference,
        DisclosureOperation operation, DisclosureRequest request, CancellationToken token);
}
