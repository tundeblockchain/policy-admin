using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PolicyAdmin.Api.Tests.Auth;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Publications;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class PublicationEndpointTests
{
    [Theory]
    [InlineData("ProductPublication")]
    [InlineData("RateChange")]
    public async Task RejectUnlinkedSubmissions(string transaction)
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Maker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Example", ["Office"], Grants, null));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Maker);
        using var result = await client.PostAsJsonAsync("/api/approvals", new { transaction, description = "Example" });
        Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
    }

    [Fact]
    public async Task BindOnlyRevisionAndReasonOnReviewAndCheckCurrentAccess()
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Checker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Example", ["Office"], Grants, null));
        var repository = new Mock<IPublicationRepository>(MockBehavior.Strict);
        var state = State();
        repository.Setup(r => r.FetchPublicationStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(state);
        repository.Setup(r => r.ChangePublicationAsync(It.IsAny<Func<PublicationState, PublicationDecision>>(),
            It.IsAny<CancellationToken>())).Returns((Func<PublicationState, PublicationDecision> decide,
            CancellationToken _) => Task.FromResult(decide(state).Outcome));
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Checker);
        const string path = "/api/publications";
        var queue = await client.GetFromJsonAsync<PublicationItem[]>(path);
        var item = Assert.Single(queue!);
        Assert.True(item.CanApprove);
        Assert.Equal(Product.ProductVersionId, item.VersionId);
        var action = $"{path}/{item.Id}/approve";
        var forged = await client.PostAsJsonAsync(action, new { item.Revision, actor = Maker });
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        var approved = await client.PostAsJsonAsync(action, new { item.Revision });
        Assert.Equal(HttpStatusCode.NoContent, approved.StatusCode);
        state = State(["approvals.fetch"]);
        var revoked = await client.PostAsJsonAsync(action, new { item.Revision });
        Assert.Equal(HttpStatusCode.Forbidden, revoked.StatusCode);
    }
}
