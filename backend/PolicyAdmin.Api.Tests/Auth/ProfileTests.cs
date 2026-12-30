using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using PolicyAdmin.Api.Auth;
using Xunit;

namespace PolicyAdmin.Api.Tests.Auth;

public sealed class ProfileTests
{
    [Theory]
    [InlineData("missing")]
    [InlineData("expired")]
    [InlineData("project")]
    [InlineData("issuer")]
    [InlineData("subject")]
    [InlineData("future")]
    [InlineData("malformed")]
    public async Task InvalidIdentityNeverQueriesDatabase(string reason)
    {
        using var host = new ProfileHost();
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = reason switch
        {
            "expired" => ProfileHost.Token(expired: true),
            "project" => ProfileHost.Token(project: "other-project"),
            "issuer" => ProfileHost.Token(issuer: "other-project"),
            "subject" => ProfileHost.Token(uid: " "),
            "future" => ProfileHost.Token(future: true),
            "malformed" => new("Bearer", "invalid"),
            _ => null
        };

        await AssertError(client, HttpStatusCode.Unauthorized);
        Assert.Empty(host.Lookups);
    }

    [Theory]
    [InlineData("pas-unmapped")]
    [InlineData("pas-disabled")]
    public async Task MissingOrInactiveProfileIsForbidden(string uid)
    {
        using var host = new ProfileHost();
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(uid);
        await AssertError(client, HttpStatusCode.Forbidden);
        Assert.Equal(uid, Assert.Single(host.Lookups));
    }

    [Theory]
    [InlineData("Broker", null)]
    [InlineData("Broker Administrator", null)]
    [InlineData("Broker Read-Only", null)]
    [InlineData("Broker", " ")]
    [InlineData("Staff", "another-brokerage")]
    public async Task InconsistentBrokerageIsForbidden(string role, string? brokerage)
    {
        using var host = new ProfileHost { Profile = new("Example", [role], [], brokerage) };
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token();
        await AssertError(client, HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("Broker")]
    [InlineData("Broker Administrator")]
    [InlineData("Broker Read-Only")]
    public async Task ProfileUsesVerifiedSubjectAndRefreshesAccessEveryRequest(string role)
    {
        using var host = new ProfileHost
        {
            Profile = new("Alex Example", [role], ["dashboard.view"], "demo-brokerage-a")
        };
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token("pas-broker");
        var response = await client.GetAsync("/api/me?uid=pas-staff&roles=Staff&brokerageId=override");
        Assert.True(response.Headers.CacheControl?.NoStore);
        var profile = await response.Content.ReadFromJsonAsync<AccessProfile>();
        Assert.NotNull(profile);
        Assert.Equal("Alex Example", profile.DisplayName);
        Assert.Equal(role, Assert.Single(profile.Roles));
        Assert.Equal("dashboard.view", Assert.Single(profile.Permissions));
        Assert.Equal("demo-brokerage-a", profile.BrokerageId);

        host.Outage = true;
        await AssertError(client, HttpStatusCode.ServiceUnavailable);
        host.Outage = false;
        host.Profile = host.Profile with { Permissions = [] };
        var refreshed = await client.GetFromJsonAsync<AccessProfile>("/api/me");
        Assert.NotNull(refreshed);
        Assert.Empty(refreshed.Permissions);
        Assert.Equal(3, host.Lookups.Count);
        Assert.All(host.Lookups, uid => Assert.Equal("pas-broker", uid));
    }

    [Fact]
    public void HostedEnvironmentRejectsEmulatorOnStartup()
    {
        using var host = new ProfileHost();
        using var hosted = host.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        var error = Assert.Throws<InvalidOperationException>(() => hosted.CreateClient());
        Assert.Contains("Firebase emulator", error.Message);
    }

    [Fact]
    public async Task HostedApiRejectsUnsignedEmulatorIdentity()
    {
        using var host = new ProfileHost();
        using var hosted = host.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("FIREBASE_AUTH_EMULATOR_HOST", "");
            builder.ConfigureTestServices(services =>
                services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme,
                    options => options.Configuration = new OpenIdConnectConfiguration()));
        });
        using var client = hosted.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token();
        await AssertError(client, HttpStatusCode.Unauthorized);
        Assert.Empty(host.Lookups);
    }

    private static async Task AssertError(HttpClient client, HttpStatusCode expected)
    {
        var response = await client.GetAsync("/api/me");
        Assert.Equal(expected, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var body = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(body);
        Assert.Equal((int)expected, body.Status);
        Assert.False(string.IsNullOrWhiteSpace(body.Title));
        Assert.True(body.Extensions.ContainsKey("traceId"));
        Assert.Null(body.Detail);
    }
}
