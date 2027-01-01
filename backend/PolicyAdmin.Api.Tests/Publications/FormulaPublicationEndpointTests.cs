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
using static PolicyAdmin.Api.Tests.Publications.FormulaPublicationTests;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class FormulaPublicationEndpointTests
{
    private const string Path = "/api/formula-publications";
    private readonly Mock<IPublicationRepository> repository = new(MockBehavior.Strict);
    private PublicationState snapshot = Snapshot();

    public FormulaPublicationEndpointTests()
    {
        repository.Setup(r => r.FetchPublicationStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(() => snapshot);
        repository.Setup(r => r.ChangePublicationAsync(
            It.IsAny<Func<PublicationState, PublicationDecision>>(),
            It.IsAny<CancellationToken>())).Returns(
            (Func<PublicationState, PublicationDecision> decide, CancellationToken _) =>
                Task.FromResult(decide(snapshot).Outcome));
    }

    [Fact]
    public async Task ShowsSimulationEvidenceAndRejectsStaleOrForgedRequests()
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Checker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Checker", ["Office"], Grants, null));
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Checker);
        FormulaTerm term = new("Life", 1.0000000000000001m, 10.0000000000000001m, 5.0000000000000001m, 0m, 0m);
        snapshot = Snapshot(grants: ["approvals.fetch", "approvals.approve"]) with
        {
            Formulas = [Formula with { Benefits = [term] }]
        };
        var item = Assert.Single((await client.GetFromJsonAsync<FormulaPublicationItem[]>(Path))!);
        Assert.True(item.CanApprove);
        Assert.Equal(Formula.FormulaVersionId, item.VersionId);
        Assert.Equal(Formula.ProductVersionId, item.Formula.ProductVersionId);
        var benefit = Assert.Single(item.Formula.Benefits);
        Assert.Equal("1.0000000000000001", benefit.RateMultiplier);
        Assert.Equal("10.0000000000000001", benefit.MedicalLoadingPercent);
        Assert.Equal("5.0000000000000001", benefit.OccupationalLoadingPercent);
        var evidence = await client.GetFromJsonAsync<Guid[]>(Path + "/evidence");
        Assert.Equal(Formula.FormulaVersionId, Assert.Single(evidence!));
        var path = $"{Path}/{item.Id}/approve";
        var forged = await client.PostAsJsonAsync(path, new { item.Revision, formulaVersionId = Guid.NewGuid() });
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
    [InlineData("rates.manage")]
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
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Path, Submission)).StatusCode);

        snapshot = Snapshot("Rejected");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(Path, Submission)).StatusCode);
        var missing = Submission with { FormulaVersionId = Guid.NewGuid() };
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Path, missing)).StatusCode);
        var invalid = Submission with { FormulaVersionId = Guid.Empty };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Path, invalid)).StatusCode);
    }

    [Fact]
    public async Task MissingProfileFetchGrantBlocksSubmissionBeforeStorage()
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Maker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Maker", ["Office"], ["rates.manage", "approvals.submit"], null));
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Maker);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Path, Submission)).StatusCode);
        repository.VerifyNoOtherCalls();
    }
}
