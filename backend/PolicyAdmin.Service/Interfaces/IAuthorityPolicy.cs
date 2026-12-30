using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Interfaces;

public interface IAuthorityPolicy
{
    AuthorityOutcome Submit(AuthorityRequest request, AuthorityActor maker,
        IReadOnlyDictionary<ApprovalTransaction, bool> requiresApproval);

    AuthorityOutcome Review(AuthorityRequest pending, AuthorityActor checker);
}
