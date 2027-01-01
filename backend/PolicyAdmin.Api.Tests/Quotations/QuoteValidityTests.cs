using PolicyAdmin.Service.Quotations;
using Xunit;

namespace PolicyAdmin.Api.Tests.Quotations;

public sealed class QuoteValidityTests
{
    private static readonly DateTimeOffset PricedAt = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ExpiryReturnedToClientMatchesDatabasePrecision()
    {
        var source = PricedAt.AddTicks(TimeSpan.TicksPerMicrosecond - 1);
        Assert.Equal(PricedAt.AddDays(1), QuoteValidity.CalculateExpiry(source, 1));
    }

    [Fact]
    public void NewRevisionsUseTheConfiguredDurationWithAThirtyDayDefault()
    {
        Assert.Equal(PricedAt.AddDays(30), QuoteValidity.CalculateExpiry(PricedAt));
        Assert.Equal(PricedAt.AddDays(1), QuoteValidity.CalculateExpiry(PricedAt, validityDays: 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidDurationsCannotCreateAHold(int days)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => QuoteValidity.CalculateExpiry(PricedAt, days));
    }

    [Theory]
    [InlineData(-1, false, true)]
    [InlineData(0, true, false)]
    [InlineData(1, true, false)]
    public void AcceptedFullQuoteExpiresAtTheSavedInstant(long offsetTicks, bool reprice, bool eligible)
    {
        var expiry = PricedAt.AddDays(7);
        var now = expiry.ToOffset(TimeSpan.FromHours(1)).AddTicks(offsetTicks);
        var result = QuoteValidity.EvaluateRevision(expiry, now, inputsUnchanged: true, isFull: true, isAccepted: true);
        Assert.Equal(reprice, result.RequiresRepricing);
        Assert.Equal(eligible, result.EligibleForConversion);
    }

    [Theory]
    [InlineData(false, true, true, true)]
    [InlineData(true, false, true, false)]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, false, false)]
    public void ChangesRequireRepricingAndQuickOrUnacceptedQuotesCannotConvert(
        bool unchanged, bool full, bool accepted, bool reprice)
    {
        var result = QuoteValidity.EvaluateRevision(PricedAt.AddDays(1), PricedAt, unchanged, full, accepted);
        Assert.Equal(reprice, result.RequiresRepricing);
        Assert.False(result.EligibleForConversion);
    }
}
