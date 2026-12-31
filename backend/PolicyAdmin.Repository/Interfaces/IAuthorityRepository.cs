using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IAuthorityRepository
{
    Task<AccessSnapshot> ReadAsync(CancellationToken token);
    Task<AccessOutcome> ChangeAsync(AuthorityLimit limit, Func<AccessSnapshot, LimitDecision> authorize,
        CancellationToken token);
}
