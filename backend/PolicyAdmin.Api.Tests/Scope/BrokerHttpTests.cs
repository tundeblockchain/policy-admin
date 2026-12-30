using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PolicyAdmin.Api.Auth;
using PolicyAdmin.Api.Scope;
using PolicyAdmin.Api.Tests.Auth;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using Xunit;

namespace PolicyAdmin.Api.Tests.Scope;

public class BrokerHttpTests
{
    private static readonly Dictionary<string, RecordAssignment> Records = new()
    {
        ["mine"] = new("demo-brokerage-a", "pas-broker"),
        ["colleague"] = new("demo-brokerage-a", "pas-colleague"),
        ["other"] = new("demo-brokerage-b", "pas-broker-b")
    };

    // These synthetic routes exist only in TestServer. They use the production authentication pipeline.
    private static async Task<WebApplication> Start(Mock<IProfileRepository> profiles)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Test" });
        builder.WebHost.UseTestServer();
        builder.Configuration["FIREBASE_AUTH_EMULATOR_HOST"] = "127.0.0.1:9099";
        builder.Configuration["Firebase:ProjectId"] = ProfileHost.Demo;
        builder.AddProfileAccess();
        builder.Services.AddSingleton(profiles.Object);

        var app = builder.Build();
        app.MapProfileAccess();
        app.MapGet("/records", (HttpContext context) =>
        {
            var scope = context.GetBrokerScope();
            return Records.Where(row => scope?.CanFetch(row.Value) == true).Select(row => row.Key).ToArray();
        });
        app.MapGet("/records/{id}", (HttpContext context, string id) =>
            Records.TryGetValue(id, out var row) && context.GetBrokerScope()?.CanFetch(row) == true
                ? Results.Ok(id) : Results.NotFound());
        app.MapPut("/records/{id}", (HttpContext context, string id) =>
            Records.TryGetValue(id, out var row) && context.GetBrokerScope()?.CanEdit(row) == true
                ? Results.NoContent() : Results.NotFound());
        await app.StartAsync();
        return app;
    }

    [Theory]
    [InlineData("pas-broker", "Broker", "demo-brokerage-a", "mine", "other")]
    [InlineData("pas-broker-b", "Broker Read-Only", "demo-brokerage-b", "other", "mine")]
    public async Task SearchAndDirectRequestsUseOnlyVerifiedScope(
        string uid, string role, string brokerage, string ownId, string foreignId)
    {
        var profiles = new Mock<IProfileRepository>(MockBehavior.Strict);
        profiles.Setup(repo => repo.FindAsync(uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Example", [role], ["customers.fetch"], brokerage));
        await using var app = await Start(profiles);
        using var client = app.GetTestClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/records")).StatusCode);
        profiles.VerifyNoOtherCalls();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(uid);
        const string forged = "?uid=pas-colleague&brokerageId=demo-brokerage-b&permissions=brokerage.viewAll";
        var visible = await client.GetFromJsonAsync<string[]>("/records" + forged);
        Assert.NotNull(visible);
        Assert.Equal(ownId, Assert.Single(visible));
        Assert.Equal(ownId, await client.GetFromJsonAsync<string>($"/records/{ownId}"));
        foreach (var id in new[] { foreignId, "colleague", "unknown" })
        {
            using var denied = await client.GetAsync($"/records/{id}{forged}");
            Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            Assert.DoesNotContain(id, await denied.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task WiderAccessIsLimitedToOneBrokerageAndRevokedOnTheNextRequest()
    {
        var profiles = new Mock<IProfileRepository>(MockBehavior.Strict);
        var narrow = new AccessProfile("Alex", ["Broker"], ["customers.fetch"], "demo-brokerage-a");
        var wide = narrow with { Permissions = ["customers.fetch", "brokerage.viewAll"] };
        profiles.SetupSequence(repo => repo.FindAsync("pas-broker", It.IsAny<CancellationToken>()))
            .ReturnsAsync(wide).ReturnsAsync(wide).ReturnsAsync(narrow);
        await using var app = await Start(profiles);
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token("pas-broker");
        var visible = await client.GetFromJsonAsync<string[]>("/records");
        Assert.NotNull(visible);
        Assert.Equal(["colleague", "mine"], visible.Order());
        Assert.Equal("colleague", await client.GetFromJsonAsync<string>("/records/colleague"));
        using var denied = await client.GetAsync("/records/colleague");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
    }

    [Theory]
    [InlineData("Broker", "mine", HttpStatusCode.NoContent)]
    [InlineData("Broker", "other", HttpStatusCode.NotFound)]
    [InlineData("Broker Read-Only", "mine", HttpStatusCode.NotFound)]
    public async Task DirectMutationCannotOverrideScopeOrReadOnly(string role, string id, HttpStatusCode expected)
    {
        var profiles = new Mock<IProfileRepository>(MockBehavior.Strict);
        profiles.Setup(repo => repo.FindAsync("pas-broker", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Example", [role], ["customers.fetch", "customers.edit"], "demo-brokerage-a"));
        await using var app = await Start(profiles);
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token("pas-broker");
        using var response = await client.PutAsync($"/records/{id}?role=Broker&brokerageId=demo-brokerage-b", null);
        Assert.Equal(expected, response.StatusCode);
    }
}
