using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IProfileRepository
{
    Task<AccessProfile?> FindAsync(string subject, CancellationToken cancellation);
}
