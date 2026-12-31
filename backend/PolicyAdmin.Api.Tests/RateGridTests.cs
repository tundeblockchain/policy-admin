using System.Data;
using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Rates;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests;

public sealed class RateGridTests
{
    private static readonly LevelTermConfiguration Demo = LevelTermConfiguration.DemoDefaults;
    private static readonly ProductVersion Product = new(Guid.NewGuid(), new(2027, 1, 1), null, "Draft",
        Demo.MinimumEntryAge, Demo.MaximumEntryAge, Demo.MaximumExpiryAge, Demo.MinimumTermYears,
        Demo.MaximumTermYears, Demo.MinimumCoverGbp, Demo.MaximumCoverGbp, Demo.AllowSingle,
        Demo.AllowJointFirstDeath, Demo.AllowAccelerated, Demo.AllowAdditional, null, null, 8, false,
        ["A"], "example", DateTime.UnixEpoch);

    [Fact]
    public void SingleBandDefaultsFitCsvButExceedExcelBudget()
    {
        var limits = new RateImportLimits();
        var grid = ProductRateGrid.CreateRateGrid(Product, limits.RowLimit(RateFileFormat.Csv), default);
        Assert.Equal(440_481, grid!.RequiredRates.Count);
        Assert.Null(ProductRateGrid.CreateRateGrid(Product, limits.RowLimit(RateFileFormat.Xlsx), default));
    }

    [Fact]
    public void RejectsHugeRangesBeforeAllocatingLives()
    {
        var ages = Product with { MaximumEntryAge = int.MaxValue - Demo.MinimumTermYears, MaximumExpiryAge = int.MaxValue };
        var terms = Product with { MinimumEntryAge = 0, MaximumTermYears = int.MaxValue, MaximumExpiryAge = int.MaxValue };
        var limits = new RateImportLimits();
        Assert.Null(ProductRateGrid.CreateRateGrid(ages, limits.MaxRows, default));
        Assert.Null(ProductRateGrid.CreateRateGrid(terms, limits.MaxRows, default));
    }

    [Fact]
    public void FinalTermAtIntegerBoundaryTerminates()
    {
        var product = Product with { MinimumEntryAge = 0, MaximumEntryAge = 0, MaximumExpiryAge = int.MaxValue,
            MinimumTermYears = int.MaxValue, MaximumTermYears = int.MaxValue };
        var grid = ProductRateGrid.CreateRateGrid(product, new RateImportLimits().MaxRows, default);
        Assert.NotEmpty(grid!.RequiredRates);
    }

    [Fact]
    public async Task StorageFailuresReturnUnavailable()
    {
        var actor = new AccessActor("staff", new("Demo", ["Staff"], ["rates.manage"], null));
        var rates = new Mock<IRateRepository>();
        var products = new Mock<IProductVersionRepository>();
        rates.Setup(r => r.FetchRateVersionsAsync(default)).ThrowsAsync(new DataException());
        products.Setup(p => p.FetchProductVersionsAsync(default)).ThrowsAsync(new TimeoutException());
        var service = new RateDraftService(products.Object, rates.Object, new RateImportService(), new());
        var upload = new RateUpload(new MemoryStream([1]), ".csv", Product.ProductVersionId, Product.EffectiveFrom, null);
        Assert.Equal(AccessOutcome.Unavailable, (await service.FetchRateVersionsAsync(actor, default)).Outcome);
        Assert.Equal(AccessOutcome.Unavailable, (await service.ImportRatesAsync(actor, upload, true, default)).Outcome);
    }
}
