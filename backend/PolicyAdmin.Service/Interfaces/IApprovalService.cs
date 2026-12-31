using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service.Interfaces;

public interface IApprovalService
{
    decimal MaximumAmount { get; }
    Task<AccessResult<ApprovalItem[]>> ListAsync(AccessActor actor, CancellationToken token);
    Task<AccessOutcome> SubmitAsync(AccessActor actor, ApprovalInput input, CancellationToken token);
    Task<AccessOutcome> ChangeAsync(AccessActor actor, Guid id, ApprovalAction action, ApprovalChange change,
        CancellationToken token);
}
