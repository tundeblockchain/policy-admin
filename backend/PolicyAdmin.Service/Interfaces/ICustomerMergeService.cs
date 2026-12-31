using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Interfaces;

public interface ICustomerMergeService
{
    Task<AccessResult<MergeComparison>> CompareCustomersAsync(AccessActor actor, string survivor, string duplicate,
        CancellationToken token);
    Task<AccessResult<MergeReview[]>> FetchPendingMergesAsync(AccessActor actor, CancellationToken token);
    Task<AccessOutcome> ProposeMergeAsync(AccessActor actor, MergeProposal proposal, CancellationToken token);
    Task<AccessOutcome> RecordMergeDecisionAsync(AccessActor actor, long id, MergeDecision decision, bool approve, CancellationToken token);
}
