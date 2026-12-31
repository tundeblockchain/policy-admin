using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IRateReviewRepository
{
    Task<PublicationRateRows> FetchPublicationRatesAsync(PublicationRateQuery query, CancellationToken token);
}
