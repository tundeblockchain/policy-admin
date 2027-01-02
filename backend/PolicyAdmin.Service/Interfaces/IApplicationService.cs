using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;

namespace PolicyAdmin.Service.Interfaces;

public interface IApplicationService
{
    Task<AccessResult<EvidenceDownload>> DownloadEvidenceAsync(AccessActor actor, string reference,
        UnderwritingRequest request, CancellationToken token);
    Task<AccessResult<UnderwritingQueue>> FetchUnderwritingQueueAsync(AccessActor actor, QueueRequest request,
        CancellationToken token);
    Task<AccessResult<UnderwritingSummary>> ProcessUnderwritingAsync(AccessActor actor, string reference,
        UnderwritingOperation operation, UnderwritingRequest request, CancellationToken token);
    Task<AccessResult<ApplicationSummary>> OpenApplicationAsync(AccessActor actor, string reference,
        CancellationToken token);
    Task<AccessResult<DisclosureSummary>> ProcessDisclosureAsync(AccessActor actor, string reference,
        DisclosureOperation operation, DisclosureRequest request, CancellationToken token);
}
