using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using Xunit;

namespace PolicyAdmin.Api.Tests.Products;

public sealed class ProductDraftTests
{
    private static readonly DateOnly Start = new(2030, 7, 1);
    private static readonly ProductDraft Draft = ProductDraft.CreateDefaults() with
    {
        EffectiveFrom = Start, MinimumCriticalIllnessGbp = 1000m, MaximumCriticalIllnessGbp = 5000m,
        CoverBands = ["Standard"]
    };
    private static readonly AccessActor Manager = new("uid", new("Test", ["Staff"], ["products.manage"], null));

    [Fact]
    public void ValidatesDatesLimitsAndGrid()
    {
        Assert.True(Draft.IsValid());
        Assert.False((Draft with { EffectiveFrom = DateOnly.MaxValue }).IsValid());
        Assert.False((Draft with { EffectiveTo = DateOnly.MaxValue }).IsValid());
        Assert.Equal(8, Draft.RatePrecision);
        Assert.False(Draft.AllowZeroRates);
        Assert.False((Draft with { EffectiveTo = Start }).IsValid());
        Assert.True((Draft with { EffectiveTo = Start.AddDays(1) }).IsValid());
        Assert.False((Draft with { MinimumCriticalIllnessGbp = null }).IsValid());
        Assert.False((Draft with { MaximumCriticalIllnessGbp = 999m }).IsValid());
        Assert.False((Draft with { MaximumCriticalIllnessGbp = 9999.001m }).IsValid());
        Assert.False((Draft with { CoverBands = [] }).IsValid());
        Assert.False((Draft with { CoverBands = ["A", "A"] }).IsValid());
        Assert.False((Draft with { CoverBands = [" "] }).IsValid());
        Assert.False((Draft with { RatePrecision = -1 }).IsValid());
        Assert.True((Draft with { RatePrecision = 0 }).IsValid());
        Assert.True((Draft with { RatePrecision = 28 }).IsValid());
        Assert.False((Draft with { RatePrecision = 29 }).IsValid());
    }

    [Theory]
    [InlineData(999, false)]
    [InlineData(1000, true)]
    [InlineData(5000, true)]
    [InlineData(5001, false)]
    public void AppliesCriticalIllnessBoundsFromVersion(int amount, bool eligible)
    {
        var config = LevelTermConfiguration.FromVersion(Draft.CreateVersion("staff"));
        var request = new LevelTermRequest(Start, CoverBasis.Single, Start.AddYears(-30), null,
            10, 100_000m, BenefitCode.CriticalIllnessAdditional, amount);
        Assert.Equal(eligible, new LevelTermService().EvaluateEligibility(config, request).Failure == null);
    }

    [Fact]
    public void LeapBirthdayFallsOnFebruary28InNonLeapYear()
    {
        var request = new LevelTermRequest(new(2030, 2, 28), CoverBasis.Single, new(2012, 2, 29), null, 10, 100_000m);
        var service = new LevelTermService();
        var config = LevelTermConfiguration.DemoDefaults;
        Assert.Null(service.EvaluateEligibility(config, request).Failure);
        Assert.Equal(EligibilityFailure.FirstEntryAge, service.EvaluateEligibility(config,
            request with { ProposedStartDate = new(2030, 2, 27) }).Failure);
    }

    [Fact]
    public async Task DeniesBrokerAndRestrictsRateManagerToReadOnly()
    {
        var repository = new Mock<IProductVersionRepository>(MockBehavior.Strict);
        var service = new ProductVersionService(repository.Object);
        AccessActor broker = new("uid", new("Test", ["Broker"], ["products.manage"], "brokerage"));
        AccessActor rates = new("uid", new("Test", ["Staff"], ["rates.manage"], null));
        Assert.Equal(AccessOutcome.Forbidden, (await service.FetchProductVersionsAsync(broker, default)).Outcome);
        Assert.Equal(AccessOutcome.Forbidden, (await service.CreateProductDraftAsync(broker, Draft, default)).Outcome);
        Assert.Equal(AccessOutcome.Forbidden, (await service.CreateProductDraftAsync(rates, Draft, default)).Outcome);
        repository.Setup(r => r.FetchProductVersionsAsync(default)).ReturnsAsync(Array.Empty<ProductVersion>());
        Assert.Equal(AccessOutcome.Allowed, (await service.FetchProductVersionsAsync(rates, default)).Outcome);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RechecksLivePermissionAndUsesServerIdentity(bool permitted)
    {
        var snapshot = new AccessSnapshot([new("uid", "verified", "Test", ["Staff"], null, true, 1)],
            [new("Staff", permitted ? ["products.manage"] : [], 1)]);
        var repository = new Mock<IProductVersionRepository>(MockBehavior.Strict);
        repository.Setup(r => r.CreateProductDraftAsync(It.IsAny<Func<AccessSnapshot, ProductVersion?>>(), default))
            .Returns((Func<AccessSnapshot, ProductVersion?> authorize, CancellationToken _) =>
                Task.FromResult(authorize(snapshot)));
        var result = await new ProductVersionService(repository.Object).CreateProductDraftAsync(Manager, Draft, default);
        if (permitted)
        {
            Assert.Equal("verified", result.Data!.ChangedBy);
            Assert.Equal("Draft", result.Data.Status);
            Assert.NotEqual(Guid.Empty, result.Data.ProductVersionId);
        }
        else
        {
            Assert.Equal(AccessOutcome.Forbidden, result.Outcome);
            Assert.Null(result.Data);
        }
    }
}
