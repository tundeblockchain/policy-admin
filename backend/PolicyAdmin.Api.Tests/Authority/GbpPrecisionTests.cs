using PolicyAdmin.Service.Policies;
using Xunit;

namespace PolicyAdmin.Api.Tests.Authority;

public sealed class GbpPrecisionTests
{
    [Fact]
    public void PrecisionIsIndependentOfTheConfiguredCeiling()
    {
        Assert.True(GbpPrecision.IsRepresentable(0.01m));
        Assert.True(GbpPrecision.IsRepresentable(1_000_000_000.01m));
        Assert.False(GbpPrecision.IsRepresentable(0.001m));
        Assert.False(GbpPrecision.IsRepresentable(80_000_000_000_000.09m));
        Assert.False(GbpPrecision.IsRepresentable(decimal.MaxValue));
    }

    [Fact]
    public void ConfigurationRequiresAPositiveExactAmount()
    {
        foreach (var invalid in new[] { 0m, -1m, 0.001m, 80_000_000_000_000.09m, decimal.MaxValue })
            Assert.Throws<InvalidOperationException>(() => new DemoApprovals { MaximumAmount = invalid }.Validate());

        new DemoApprovals { MaximumAmount = 0.01m }.Validate();
    }
}
