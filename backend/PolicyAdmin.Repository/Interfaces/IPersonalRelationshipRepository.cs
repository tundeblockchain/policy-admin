using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IPersonalRelationshipRepository
{
    Task<RelationshipSnapshot> FetchPersonalRelationshipsAsync(CustomerFilter scope, string reference,
        CancellationToken token);

    Task<AccessOutcome> SavePersonalRelationshipAsync(string reference, string relatedReference,
        Func<AccessSnapshot, RelationshipSnapshot, string?, AccessResult<RelationshipWrite>> authorize,
        CancellationToken token);
}
