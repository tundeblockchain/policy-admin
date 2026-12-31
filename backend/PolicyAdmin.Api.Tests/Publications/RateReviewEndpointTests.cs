using System.Net;
using System.Net.Http.Json;
using System.Text;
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

public sealed class RateReviewEndpointTests
{
    [Fact]
    public async Task BindFiltersAndProtectFormulaLikeCodesOnCsvExport()
    {
        using var host = new ProfileHost();
        host.Profiles.Setup(p => p.FindAsync(Checker, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Example", ["Office"], Grants, null));
        var publications = new Mock<IPublicationRepository>(MockBehavior.Strict);
        var state = State() with { Rows = [Pending with { RateVersionId = Rate.RateVersionId }] };
        publications.Setup(r => r.FetchPublicationStateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(state);
        var rates = new Mock<IRateReviewRepository>(MockBehavior.Strict);
        PublicationRateFilter filter = new(35, false, 20, "Life", "A");
        PublicationRateQuery query = new(Rate.RateVersionId, null, filter, 0, 50);
        PublicationRate safe = new(35, false, null, null, 20, "Life", "A", 1.25m, null);
        PublicationRate[] rows =
        [
            safe with { CoverBand = "=1+2" }, safe with { CoverBand = "\t@value" },
            safe with { CoverBand = "A,\"B\"" }, safe with { CoverBand = "-1" }
        ];
        rates.Setup(r => r.FetchPublicationRatesAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PublicationRateRows(1, [safe]));
        var export = query with { Filter = new(), Take = 25_000 };
        rates.Setup(r => r.FetchPublicationRatesAsync(export, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PublicationRateRows(rows.Length, rows));
        using var app = host.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(publications.Object);
            services.AddSingleton(rates.Object);
        }));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Checker);
        var path = $"/api/publications/{Pending.Id}/rates";
        var page = await client.GetFromJsonAsync<RateReviewPage>(
            path + "?age=35&smoker=false&termYears=20&benefitCode=Life&coverBand=A");
        Assert.Equal("1.25", Assert.Single(page!.Items).AnnualRate);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(path + "?pageSize=201")).StatusCode);
        var exportPath = path + "/export?expectedPreviousRateVersionId=";
        Assert.Equal(HttpStatusCode.Conflict, (await client.GetAsync(exportPath + Guid.NewGuid())).StatusCode);
        using var csv = await client.GetAsync(exportPath + Guid.Empty);
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.Equal("text/csv", csv.Content.Headers.ContentType!.MediaType);
        Assert.True(csv.Headers.CacheControl!.NoStore);
        var bytes = await csv.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble));
        var text = Encoding.UTF8.GetString(bytes);
        Assert.Contains("\"'=1+2\"", text);
        Assert.Contains("\"'\t@value\"", text);
        Assert.Contains("\"A,\"\"B\"\"\"", text);
        Assert.Contains("\"'-1\"", text);
    }
}
