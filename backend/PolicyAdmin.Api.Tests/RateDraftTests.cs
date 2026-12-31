using System.Text;
using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Rates;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests;

public sealed class RateDraftTests
{
    private static readonly AccessActor Staff = new("staff", new("Example", ["Rating"], ["rates.manage"], null));
    private static readonly DateOnly Start = new(2027, 1, 1);
    private static readonly ProductVersion Product = new(Guid.NewGuid(), Start, null, "Draft",
        35, 35, 55, 20, 20, 1000, 2000, false, true, false, false,
        null, null, 8, false, ["A"], "example", DateTime.UnixEpoch);
    private readonly Mock<IProductVersionRepository> products = new(MockBehavior.Strict);
    private readonly Mock<IRateRepository> rates = new(MockBehavior.Strict);

    private static RateUpload Upload(string value = "1.25")
    {
        var csv = $"""
            Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate
            Joint,35,false,35,false,20,Life,A,1.25
            Joint,35,true,35,false,20,Life,A,{value}
            Joint,35,true,35,true,20,Life,A,1.25
            """;
        return new(new MemoryStream(Encoding.UTF8.GetBytes(csv)), ".csv", Product.ProductVersionId, Start, null);
    }

    private RateDraftService CreateService(ProductVersion product, RateImportLimits? limits = null)
    {
        products.Setup(p => p.FetchProductVersionsAsync(default)).ReturnsAsync(new[] { product });
        return new(products.Object, rates.Object, new RateImportService(limits), limits ?? new());
    }

    [Fact]
    public async Task DeniesBrokerOrMissingPermissionBeforeReadingConfiguration()
    {
        var service = CreateService(Product);
        AccessProfile[] profiles = [new("Test", ["Broker"], ["rates.manage"], "brokerage"),
            new("Test", ["Rating"], [], null), new("Test", ["Broker"], ["rates.manage"], null)];
        foreach (var profile in profiles)
        {
            var actor = Staff with { Profile = profile };
            var result = await service.ImportRatesAsync(actor, Upload(), true, default);
            Assert.Equal(AccessOutcome.Forbidden, result.Outcome);
            Assert.Equal(AccessOutcome.Forbidden, (await service.FetchRateVersionsAsync(actor, default)).Outcome);
        }
        products.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("0", false, "ZeroRate")]
    [InlineData("0", true, null)]
    [InlineData("1.12345678", false, null)]
    [InlineData("1.123456789", false, "RatePrecision")]
    public async Task AppliesProductSettingsWithoutWritingPreview(string value, bool zero, string? error)
    {
        var service = CreateService(Product with { AllowZeroRates = zero });
        var result = await service.ImportRatesAsync(Staff, Upload(value), false, default);
        Assert.Equal(error, result.Data!.Errors.FirstOrDefault()?.Code);
        Assert.Null(result.Data.RateVersionId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RechecksGrantBeforeSavingCanonicalDraft(bool allowed)
    {
        var service = CreateService(Product);
        rates.Setup(r => r.SaveRateDraftAsync(It.IsAny<RateDraft>(),
                It.IsAny<Func<AccessSnapshot, string?>>(), default))
            .ReturnsAsync((RateDraft draft, Func<AccessSnapshot, string?> authorize, CancellationToken _) =>
            {
                Assert.Equal("Draft", draft.Version.Status);
                Assert.Equal(3, draft.Entries.Length);
                Assert.Contains(draft.Entries, row => !row.FirstSmoker && row.SecondSmoker == true);
                var actor = authorize(new([new("staff", "example", "Test", ["Rating"], null, true, 1)],
                    [new("Rating", allowed ? ["rates.manage"] : [], 1)]));
                Assert.Equal(allowed ? "example" : null, actor);
                return actor != null;
            });
        var result = await service.ImportRatesAsync(Staff, Upload(), true, default);
        Assert.Equal(allowed ? AccessOutcome.Allowed : AccessOutcome.Forbidden, result.Outcome);
        Assert.Equal(allowed, result.Data?.RateVersionId.HasValue ?? false);
    }

    [Fact]
    public async Task InvalidDraftNeverReachesStorage()
    {
        var service = CreateService(Product);
        var result = await service.ImportRatesAsync(Staff, Upload("0"), true, default);
        Assert.Null(result.Data!.RateVersionId);
        Assert.NotEmpty(result.Data.Errors);
    }

    [Fact]
    public async Task BoundsCombinatorialExpansion()
    {
        var service = CreateService(Product, new() { MaxRows = 2 });
        var result = await service.ImportRatesAsync(Staff, Upload(), true, default);
        Assert.Equal("GridTooLarge", Assert.Single(result.Data!.Errors).Code);
    }
}
