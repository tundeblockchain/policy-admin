using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface ICustomerMergeRepository
{
    Task<MergeState> FetchMergeStateAsync(string[]? references, CancellationToken token);
    Task<AccessOutcome> SaveMergeChangesAsync(string[]? references, long? id,
        Func<MergeState, AccessResult<MergeCommand>> validate, CancellationToken token);
}
