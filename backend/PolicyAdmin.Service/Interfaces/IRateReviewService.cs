using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Publications;

namespace PolicyAdmin.Service.Interfaces;

public interface IRateReviewService
{
    Task<AccessResult<RateReviewPage>> FetchRatePageAsync(AccessActor actor, Guid id, PublicationRateFilter filter,
        int page, int pageSize, CancellationToken token);

    Task<AccessResult<IAsyncEnumerable<RateComparison>>> ExportRatesAsync(AccessActor actor, Guid id,
        PublicationRateFilter filter, CancellationToken token, Guid? expectedPreviousRateVersionId = null);
}
