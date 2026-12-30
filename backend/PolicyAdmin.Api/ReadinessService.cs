using System.Data.Common;

namespace PolicyAdmin.Api;

internal sealed class ReadinessService(IReadinessRepository repository)
{
    public async Task<bool> IsReadyAsync(CancellationToken request)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(request);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            return await repository.CheckAsync(deadline.Token);
        }
        catch (OperationCanceledException) when (!request.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception error) when (error is DbException or TimeoutException or IOException)
        {
            return false;
        }
    }
}
