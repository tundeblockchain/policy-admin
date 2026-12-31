using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Interfaces;

public interface IAuthorityService
{
    Task<AccessResult<AuthorityLimit[]>> ListAsync(AccessActor actor, CancellationToken token);
    Task<AccessOutcome> SaveAsync(AccessActor actor, AuthorityLimit limit, CancellationToken token);
}
