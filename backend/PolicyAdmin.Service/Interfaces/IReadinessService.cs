namespace PolicyAdmin.Service.Interfaces;

public interface IReadinessService
{
    Task<bool> IsReadyAsync(CancellationToken request);
}
