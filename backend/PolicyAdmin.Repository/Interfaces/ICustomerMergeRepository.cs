using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface ICustomerMergeRepository
{
    Task<MergeState> ReadAsync(string[]? references, CancellationToken token);
    Task<AccessOutcome> WriteAsync(string[]? references, long? id,
        Func<MergeState, AccessResult<MergeCommand>> validate, CancellationToken token);
}
