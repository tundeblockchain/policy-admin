namespace PolicyAdmin.Repository.Interfaces;

public interface IReadinessRepository
{
    Task<bool> CheckAsync(CancellationToken cancellationToken);
}
