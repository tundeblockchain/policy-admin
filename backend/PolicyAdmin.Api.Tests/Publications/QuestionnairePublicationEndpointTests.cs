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
using static PolicyAdmin.Api.Tests.Publications.QuestionnairePublicationTests;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class QuestionnairePublicationEndpointTests
{
    private const string Path = "/api/questionnaire-publications";
    private readonly Mock<IQuestionnairePublicationRepository> repository = new(MockBehavior.Strict);
    private QuestionnairePublicationState snapshot = Snapshot();

    public QuestionnairePublicationEndpointTests()
    {
        repository.Setup(r => r.FetchPublicationsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => snapshot);
        repository.Setup(r => r.ChangePublicationAsync(
            It.IsAny<Func<QuestionnairePublicationState, QuestionnairePublicationDecision>>(),
            It.IsAny<CancellationToken>())).Returns(
            (Func<QuestionnairePublicationState, QuestionnairePublicationDecision> decide, CancellationToken _) =>
                Task.FromResult(decide(snapshot).Outcome));
    }

    [Fact]
    public async Task ShowsLinkedDefinitionsAndRejectsStaleOrForgedRequests()
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Checker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Checker", ["Office"], Grants, null));
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Checker);
        snapshot = Snapshot(grants: ["approvals.fetch", "approvals.approve"]);
        var item = Assert.Single((await client.GetFromJsonAsync<QuestionnairePublicationItem[]>(Path))!);
        Assert.True(item.CanApprove);
        Assert.Equal(Pair.QuestionnaireVersionId, item.Questionnaire.QuestionnaireVersionId);
        Assert.Equal(Pair.RuleVersionId, item.RuleVersion.RuleVersionId);
        Assert.Equal(Assert.Single(item.Questionnaire.Fields).Code, Assert.Single(item.RuleVersion.Rules).FieldCode);

        var path = $"{Path}/{item.Id}/approve";
        var forged = await client.PostAsJsonAsync(path, new { item.Revision, ruleVersionId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        var stale = await client.PostAsJsonAsync(path, new { revision = item.Revision - 1 });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var approved = await client.PostAsJsonAsync(path, new { item.Revision });
        Assert.Equal(HttpStatusCode.NoContent, approved.StatusCode);

        snapshot = Snapshot(grants: ["approvals.fetch"]);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(path, new { item.Revision })).StatusCode);
    }

    [Theory]
    [InlineData("approvals.fetch")]
    [InlineData("approvals.submit")]
    [InlineData("products.manage")]
    public async Task SubmitRechecksEachGrantInTheLockedSnapshot(string revoked)
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Maker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Maker", ["Office"], Grants, null));
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Maker);
        snapshot = Snapshot("Rejected", Grants.Except([revoked]).ToArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Path, Pair)).StatusCode);

        snapshot = Snapshot("Rejected");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(Path, Pair)).StatusCode);
        var missing = Pair with { RuleVersionId = Guid.NewGuid() };
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Path, missing)).StatusCode);
        var invalid = Pair with { RuleVersionId = Guid.Empty };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Path, invalid)).StatusCode);
    }

    [Fact]
    public async Task MissingProfileFetchGrantBlocksSubmissionBeforeStorage()
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Maker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Maker", ["Office"], ["products.manage", "approvals.submit"], null));
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Maker);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Path, Pair)).StatusCode);
        repository.VerifyNoOtherCalls();
    }
}
