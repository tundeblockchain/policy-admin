using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Interfaces;

public interface IProfileService
{
    Task<(AccessProfile? Profile, bool Unavailable)> ResolveAsync(
        string subject, CancellationToken cancellation);
}
