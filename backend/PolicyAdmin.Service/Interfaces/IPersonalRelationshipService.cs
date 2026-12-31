using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Interfaces;

public interface IPersonalRelationshipService
{
    Task<AccessResult<PersonalRelationshipView[]>> FetchPersonalRelationshipsAsync(
        AccessActor actor, string reference, CancellationToken token);

    Task<AccessOutcome> SavePersonalRelationshipAsync(AccessActor actor, string reference, Guid? id,
        PersonalRelationshipInput input, CancellationToken token);
}
