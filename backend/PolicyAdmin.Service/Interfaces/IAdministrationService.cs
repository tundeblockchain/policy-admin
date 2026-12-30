using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Interfaces;

public interface IAdministrationService
{
    Task<AccessResult<ManagedUser[]>> UsersAsync(AccessActor actor, CancellationToken token);
    Task<AccessResult<RoleCatalog>> RolesAsync(AccessActor actor, CancellationToken token);
    Task<AccessOutcome> CreateRoleAsync(AccessActor actor, RoleChange change, CancellationToken token);
    Task<AccessOutcome> UpdateRoleAsync(AccessActor actor, RoleChange change, CancellationToken token);
    Task<AccessOutcome> UpdateUserAsync(AccessActor actor, Assignment change, CancellationToken token);
}
