using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IRateRepository
{
    Task<RateVersionSummary[]> FetchRateVersionsAsync(CancellationToken token);
    Task<bool> SaveRateDraftAsync(RateDraft draft, Func<AccessSnapshot, string?> authorize, CancellationToken token);
}
