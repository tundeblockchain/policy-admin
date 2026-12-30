using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests;

public sealed class HealthTests
{
    [Fact]
    public async Task DatabaseFailureLeavesLivenessHealthyAndReadinessRecovers()
    {
        var database = new Probe();
        using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IReadinessRepository>(database)));
        using var client = app.CreateClient();

        var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.True(live.Headers.CacheControl?.NoStore);
        Assert.Equal(0, database.Calls);

        var unavailable = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
        Assert.True(unavailable.Headers.CacheControl?.NoStore);
        Assert.DoesNotContain("sensitive", await unavailable.Content.ReadAsStringAsync());
        var problem = await unavailable.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Service unavailable", problem?.Title);
        Assert.Equal(503, problem?.Status);
        Assert.Contains("traceId", problem!.Extensions.Keys);

        database.Failure = null;
        var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.True(ready.Headers.CacheControl?.NoStore);
        Assert.Equal(2, database.Calls);
    }

    [Fact]
    public async Task ProbeTimeoutFailsClosed()
    {
        var database = new Probe { Failure = new TimeoutException() };
        Assert.False(await new ReadinessService(database).IsReadyAsync(CancellationToken.None));
    }

    [Fact]
    public async Task DisconnectedCallerCancelsProbe()
    {
        using var request = new CancellationTokenSource();
        request.Cancel();
        var service = new ReadinessService(new Probe());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.IsReadyAsync(request.Token));
    }

    private sealed class Probe : IReadinessRepository
    {
        public int Calls { get; private set; }
        public Exception? Failure { get; set; } = new NpgsqlException("sensitive connection details");

        public Task<bool> CheckAsync(CancellationToken cancellationToken)
        {
            Calls++;
            cancellationToken.ThrowIfCancellationRequested();
            return Failure is null ? Task.FromResult(true) : Task.FromException<bool>(Failure);
        }
    }
}
