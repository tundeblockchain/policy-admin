using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IApprovalRepository
{
    Task<ApprovalState> ReadAsync(CancellationToken token);
    Task<AccessOutcome> ChangeAsync(Guid id, Func<ApprovalState, ApprovalDecision> decide, CancellationToken token);
}
