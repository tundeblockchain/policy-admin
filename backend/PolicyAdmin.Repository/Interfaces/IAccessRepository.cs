using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IAccessRepository
{
    Task<AccessSnapshot> ReadAsync(CancellationToken cancellation);
    Task<AccessOutcome> ChangeAsync(AccessChange change, Func<AccessSnapshot, Decision> authorize,
        CancellationToken cancellation);
}
