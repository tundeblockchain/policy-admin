using System.Net;
using Microsoft.AspNetCore.Hosting;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PolicyAdmin.Api.Tests.Auth;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Simulations;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;

namespace PolicyAdmin.Api.Tests.Simulations;

public sealed class FormulaEndpointTests
{
    private const string Path = "/api/formulas";
    private static readonly Guid ProductId = Product.ProductVersionId;
    private static readonly Guid RateId = Rate.RateVersionId;
    private readonly Mock<IFormulaRepository> repository = new(MockBehavior.Strict);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RejectsBrokerAndMissingGrantBeforeLoadingHistory(bool broker)
    {
        using var host = new ProfileHost();
        AccessProfile profile = broker ? new("Demo", ["Broker"], ["rates.manage"], "brokerage")
            : new("Demo", ["Staff"], ["products.manage"], null);
        host.Profiles.Setup(p => p.FindAsync(Maker, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        using var app = host.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton(repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Maker);
        foreach (var route in new[] { "", "/defaults", "/simulations", "/simulations/" + Guid.NewGuid() })
        {
            var response = await client.GetAsync($"{Path}{route}?productVersionId={ProductId}");
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PersistsVerifiedFormulaAndBothSidesOfComparison()
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Maker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Office", ["Office"], ["rates.manage"], null));
        var products = new Mock<IProductVersionRepository>(MockBehavior.Strict);
        products.Setup(p => p.FetchProductVersionsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(State().Products);
        var rates = new Mock<IRateRepository>(MockBehavior.Strict);
        rates.Setup(r => r.FetchRateVersionsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(State().Rates);
        var live = State().Access;
        repository.Setup(r => r.SaveFormulaAsync(It.IsAny<FormulaVersion>(),
                It.IsAny<Func<AccessSnapshot, string?>>(), It.IsAny<CancellationToken>()))
            .Returns((FormulaVersion row, Func<AccessSnapshot, string?> verify, CancellationToken _) =>
                Task.FromResult(verify(live) is { } actor ? row with { ChangedBy = actor } : null));
        using var app = host.WithWebHostBuilder(builder => builder.UseSetting("Simulations:MaxScenarios", "1")
            .ConfigureTestServices(services =>
        {
            services.AddSingleton(repository.Object);
            services.AddSingleton(products.Object);
            services.AddSingleton(rates.Object);
        }));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Maker);
        var defaults = await client.GetFromJsonAsync<FormulaRequest>($"{Path}/defaults?productVersionId={ProductId}");
        Assert.Equal("AwayFromZero", defaults!.Rounding);
        Assert.Equal(1, defaults.MaxScenarios);
        var invalid = defaults with { Benefits = [defaults.Benefits.First(), defaults.Benefits.First()] };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Path, invalid)).StatusCode);
        using var saved = await client.PostAsJsonAsync(Path, defaults);
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        var formula = (await saved.Content.ReadFromJsonAsync<FormulaVersion>())!;
        Assert.Equal("staff@example.test", formula.ChangedBy);
        repository.Setup(r => r.FetchFormulasAsync(ProductId, It.IsAny<CancellationToken>())).ReturnsAsync([formula]);
        repository.Setup(r => r.FetchRatesAsync(RateId, It.IsAny<SimulationKey[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new SimulationRate(0.92m)]);
        repository.Setup(r => r.SaveSimulationAsync(It.IsAny<SimulationDetail>(),
                It.IsAny<Func<AccessSnapshot, string?>>(), It.IsAny<CancellationToken>()))
            .Returns((SimulationDetail row, Func<AccessSnapshot, string?> verify, CancellationToken _) =>
                Task.FromResult(verify(live) is null ? null : row));

        const string simulate = Path + "/simulations";
        var scenario = new ScenarioRequest(Start, 36, false, null, null, 25, "Monthly", [new("Life", "A", 250000)]);
        var request = new SimulationRequest(ProductId, formula.FormulaVersionId, RateId,
            formula.FormulaVersionId, RateId, [scenario]);
        var duplicate = request with { Scenarios = [scenario with { Covers = [.. scenario.Covers, .. scenario.Covers] }] };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(simulate, duplicate)).StatusCode);
        var oversized = request with { Scenarios = [scenario, scenario] };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(simulate, oversized)).StatusCode);
        using var response = await client.PostAsJsonAsync(simulate, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        var result = (await response.Content.ReadFromJsonAsync<SimulationDetail>())!;
        Assert.Equal(2, result.Results.Length);
        Assert.All(result.Results, row => Assert.Equal(230m, row.AnnualGbp));
        var id = result.Batch.BatchId;
        repository.Setup(r => r.FetchSimulationAsync(ProductId, id, It.IsAny<CancellationToken>())).ReturnsAsync(result);
        var history = await client.GetFromJsonAsync<SimulationDetail>($"{simulate}/{id}?productVersionId={ProductId}");
        Assert.Equal(result.Benefits, history!.Benefits);

        live = State([]).Access;
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(simulate, request)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Path, defaults)).StatusCode);
    }
}
