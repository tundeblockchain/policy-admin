using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PolicyAdmin.Api.Tests.Auth;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using Xunit;

namespace PolicyAdmin.Api.Tests.Administration;

public sealed class AdministrationTests
{
    private static readonly AccessProfile Viewer = new("Viewer", ["Staff"], ["roles.fetch"], null);

    private static readonly ManagedUser Caller = new("caller", "viewer@example.test", "Viewer", ["Staff"], null, true, 1);

    private readonly Mock<IAccessRepository> repository = new(MockBehavior.Strict);

    private HttpClient Client(ProfileHost host, AccessProfile profile)
    {
        host.Profiles.Setup(repo => repo.FindAsync("caller", It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        var client = host.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddScoped(_ => repository.Object))).CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token("caller");
        return client;
    }

    [Fact]
    public async Task FetchPermissionOnlyExposesItsOwnResource()
    {
        using var host = new ProfileHost();
        using var client = Client(host, Viewer);
        repository.Setup(repo => repo.ReadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessSnapshot([Caller], [new("Staff", Viewer.Permissions, 1)]));

        var response = await client.GetAsync("/api/admin/roles");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("customers.approve", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/users")).StatusCode);
        var denied = await client.PostAsJsonAsync("/api/admin/roles", new { name = "New", permissions = new[] { "roles.fetch" } });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        repository.Verify(repo => repo.ReadAsync(It.IsAny<CancellationToken>()), Times.Once);
        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("users", "missing")]
    [InlineData("roles", "missing")]
    [InlineData("users", "blank")]
    [InlineData("roles", "blank")]
    [InlineData("users", "disabled")]
    [InlineData("roles", "disabled")]
    [InlineData("users", "revoked")]
    [InlineData("roles", "revoked")]
    public async Task ReadRequiresCurrentMappedActorAndGrant(string area, string condition)
    {
        using var host = new ProfileHost();
        string[] permissions = ["users.fetch", "roles.fetch"];
        using var client = Client(host, Viewer with { Permissions = permissions });
        var actor = condition switch
        {
            "missing" => Caller with { Uid = "different" },
            "blank" => Caller with { Username = " " },
            "disabled" => Caller with { Active = false },
            _ => Caller
        };
        var role = new ManagedRole("Staff", condition == "revoked" ? [] : permissions, 1);
        repository.Setup(repo => repo.ReadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessSnapshot([actor], [role]));

        using var response = await client.GetAsync($"/api/admin/{area}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain("Viewer", await response.Content.ReadAsStringAsync());
        repository.Verify(repo => repo.ReadAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BrokerWithConflictingGrantsCannotUseAdministration()
    {
        using var host = new ProfileHost();
        using var client = Client(host, new("Broker", ["Broker"], ["users.fetch", "users.edit"], "scope"));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/users")).StatusCode);
        var response = await client.PutAsJsonAsync("/api/admin/users",
            new Assignment("caller", ["System Administrator"], true, 1));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("System Administrator", HttpStatusCode.NoContent)]
    [InlineData("Admin", HttpStatusCode.Forbidden)]
    public async Task RoleCreationRechecksTheAuthenticatedActor(string role, HttpStatusCode expected)
    {
        using var host = new ProfileHost();
        using var client = Client(host, Viewer with { Permissions = ["roles.edit"] });
        var current = new AccessSnapshot([new("caller", "admin@example.test", "Caller", [role], null, true, 1)],
            [new(role, ["roles.edit"], 1)]);
        repository.Setup(repo => repo.ChangeAsync(It.IsAny<RoleChange>(),
                It.IsAny<Func<AccessSnapshot, Decision>>(), It.IsAny<CancellationToken>()))
            .Returns((AccessChange _, Func<AccessSnapshot, Decision> authorize, CancellationToken _) =>
            {
                var decision = authorize(current);
                Assert.Equal(expected == HttpStatusCode.NoContent ? "admin@example.test" : null, decision.Actor);
                return Task.FromResult(decision.Outcome);
            });
        var response = await client.PostAsJsonAsync("/api/admin/roles",
            new { name = "Reviewer", permissions = new[] { "customers.fetch" }, actor = "spoofed" });
        Assert.Equal(expected, response.StatusCode);
    }
}
