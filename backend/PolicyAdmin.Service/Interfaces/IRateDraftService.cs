using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Rates;

namespace PolicyAdmin.Service.Interfaces;

public interface IRateDraftService
{
    Task<AccessResult<RateVersionSummary[]>> FetchRateVersionsAsync(AccessActor actor, CancellationToken token);
    Task<AccessResult<RateImportResult>> ImportRatesAsync(AccessActor actor, RateUpload upload,
        bool saveDraft, CancellationToken token);
}
