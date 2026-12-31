using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IPublicationRepository
{
    Task<PublicationState> FetchPublicationStateAsync(CancellationToken token);
    Task<AccessOutcome> ChangePublicationAsync(Func<PublicationState, PublicationDecision> decide,
        CancellationToken token);
}
