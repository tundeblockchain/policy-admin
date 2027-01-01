using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PolicyAdmin.Api.Tests.Auth;
using PolicyAdmin.Repository.Models;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Quotations;

public sealed class QuoteEndpointTests
{
    private const string Path = "/api/quotes";

    [Theory]
    [InlineData(false, HttpStatusCode.Forbidden)]
    [InlineData(true, HttpStatusCode.NotFound)]
    public async Task DenyWithoutCustomerReadAndConcealUnassignedCustomer(bool canRead, HttpStatusCode expected)
    {
        using var host = new ProfileHost();
        const string brokerage = "demo-brokerage";
        var fixture = new QuoteFixture(brokerage, canRead ? [Calculate, "customers.fetch"] : [Calculate]);
        host.Profiles.Setup(p => p.FindAsync(Maker, It.IsAny<CancellationToken>())).ReturnsAsync(fixture.Actor.Profile);
        fixture.Transaction.Setup(t => t.FetchCustomerAsync(new CustomerFilter(brokerage, Maker), Customer))
            .ReturnsAsync((CustomerRecord?)null);
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(fixture.Repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Maker);
        using var response = await client.PostAsJsonAsync(Path, Full);
        Assert.Equal(expected, response.StatusCode);
        Assert.DoesNotContain(Customer, await response.Content.ReadAsStringAsync());
        Assert.Null(fixture.Saved);
    }

    [Fact]
    public async Task PreventPriceOverridesAndHideUnauthorisedBreakdownInJson()
    {
        using var host = new ProfileHost();
        var fixture = new QuoteFixture(grants: [Calculate]);
        fixture.ReturnRates(1m);
        host.Profiles.Setup(p => p.FindAsync(Maker, It.IsAny<CancellationToken>())).ReturnsAsync(fixture.Actor.Profile);
        using var app = host.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(fixture.Repository.Object)));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token(Maker);
        var forged = new
        {
            Quick.Kind, Quick.ProposedStartDate, Quick.FirstLife, Quick.TermYears, Quick.Frequency, Quick.LifeCoverGbp,
            RateVersionId = Rate.RateVersionId
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(Path, forged)).StatusCode);
        Assert.Null(fixture.Saved);
        using var response = await client.PostAsJsonAsync(Path, Quick);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("QUO-000001", json);
        Assert.DoesNotContain("breakdown", json);
        Assert.DoesNotContain("annualRate", json);
        Assert.DoesNotContain("dateOfBirth", json);
    }
}
