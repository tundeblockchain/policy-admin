using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Interfaces;

public interface ICustomerMergeService
{
    Task<AccessResult<MergeComparison>> CompareAsync(AccessActor actor, string survivor, string duplicate,
        CancellationToken token);
    Task<AccessResult<MergeReview[]>> PendingAsync(AccessActor actor, CancellationToken token);
    Task<AccessOutcome> ProposeAsync(AccessActor actor, MergeProposal proposal, CancellationToken token);
    Task<AccessOutcome> DecideAsync(AccessActor actor, long id, MergeDecision decision, bool approve, CancellationToken token);
}
