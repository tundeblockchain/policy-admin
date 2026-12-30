using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using PolicyAdmin.Repository;
using Xunit;

namespace PolicyAdmin.Api.Tests;

public sealed class DatabaseConfigurationTests
{
    [Fact]
    public void PackagedSettingsLeaveTheConnectionStringEmpty()
    {
        var settings = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();

        Assert.Equal(string.Empty, settings.GetConnectionString(ConnectionStringNames.PolicyAdmin));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("sensitive-invalid-string")]
    [InlineData("Host=localhost;Port=sensitive-invalid-port")]
    [InlineData("Password=sensitive-missing-host")]
    public async Task BadConfigurationOnlyAffectsReadiness(string? connection)
    {
        using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [ConnectionStringNames.PolicyAdminKey] = connection
                })));
        using var client = app.CreateClient();

        using var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.True(ready.Headers.CacheControl?.NoStore);
        var body = await ready.Content.ReadAsStringAsync();
        Assert.DoesNotContain("sensitive", body);
        Assert.DoesNotContain("Npgsql", body);
        Assert.DoesNotContain("PolicyAdmin", body);
        var problem = await ready.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Service unavailable", problem?.Title);
        Assert.Equal(503, problem?.Status);
        Assert.Null(problem?.Detail);
        Assert.Contains("traceId", problem!.Extensions.Keys);

        using var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }
}
