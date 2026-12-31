using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using PolicyAdmin.Api.Tests.Auth;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Rates;
using Xunit;

namespace PolicyAdmin.Api.Tests;

public sealed class RateEndpointTests
{
    [Theory]
    [InlineData("/api/rate-imports/preview", true, HttpStatusCode.OK)]
    [InlineData("/api/rate-imports", true, HttpStatusCode.OK)]
    [InlineData("/api/rate-imports", false, HttpStatusCode.Forbidden)]
    public async Task MultipartRequestUsesProductGridAndCurrentPermission(string path, bool granted, HttpStatusCode status)
    {
        using var host = new ProfileHost();
        AccessProfile profile = new("Example", ["Staff"], granted ? ["rates.manage"] : [], null);
        host.Profiles.Setup(p => p.FindAsync("pas-staff", It.IsAny<CancellationToken>())).ReturnsAsync(profile);
        ProductVersion product = new(Guid.NewGuid(), new(2027, 1, 1), null, "Draft",
            35, 35, 55, 20, 20, 1000, 2000, true, false, false, false,
            null, null, 8, false, ["A"], "example", DateTime.UnixEpoch);
        var products = new Mock<IProductVersionRepository>();
        products.Setup(p => p.FetchProductVersionsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new[] { product });
        var rates = new Mock<IRateRepository>(MockBehavior.Strict);
        rates.Setup(r => r.SaveRateDraftAsync(It.IsAny<RateDraft>(), It.IsAny<Func<AccessSnapshot, string?>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);
        using var app = host.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(products.Object);
            services.AddSingleton(rates.Object);
        }));
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token();
        const string csv = """
            Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate
            Single,35,false,,,20,Life,A,1.25
            Single,35,true,,,20,Life,A,1.50
            """;
        using var multipart = new MultipartFormDataContent
        {
            { new StringContent(product.ProductVersionId.ToString()), "productVersionId" },
            { new StringContent("2027-01-01"), "effectiveFrom" },
            { new StringContent(csv), "file", "rates.csv" }
        };
        using var response = await client.PostAsync(path, multipart);
        Assert.Equal(status, response.StatusCode);
        var save = granted && path == "/api/rate-imports";
        rates.Verify(r => r.SaveRateDraftAsync(It.IsAny<RateDraft>(), It.IsAny<Func<AccessSnapshot, string?>>(),
            It.IsAny<CancellationToken>()), save ? Times.Once() : Times.Never());
        if (granted)
        {
            var result = await response.Content.ReadFromJsonAsync<RateImportResult>();
            Assert.Equal(2, result!.RowCount);
            Assert.Equal(save, result.RateVersionId.HasValue);
        }
    }
}
