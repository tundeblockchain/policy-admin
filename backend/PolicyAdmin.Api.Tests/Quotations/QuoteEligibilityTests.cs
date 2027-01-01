using Xunit;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Quotations;

public sealed class QuoteEligibilityTests
{
    [Fact]
    public async Task LinkedLifeBornAfterStartGetsDateGuidanceInsteadOfNegativeAge()
    {
        var fixture = new QuoteFixture();
        fixture.AllowCustomer(new(null, null), Customer, -1);
        var result = await fixture.Price(Full);
        Assert.Equal("The first life’s date of birth must be before the proposed start date.", result.EligibilityMessage);
    }

    [Fact]
    public async Task UsesAgeAtLastBirthdayAndTheSelectedProductsExactAge()
    {
        var fixture = new QuoteFixture();
        fixture.Snapshot.Products[0] = fixture.Snapshot.Products[0] with
        {
            MinimumEntryAge = 35, MaximumEntryAge = 35, MaximumTermYears = 20
        };
        var birthdayTomorrow = Quick.ProposedStartDate.AddYears(-35).AddDays(1);
        var result = await fixture.Price(Quick with { FirstLife = new(false, birthdayTomorrow) });
        Assert.Equal("FirstEntryAge", result.Failure);
        Assert.Equal("The first life is aged 34 on the proposed start date. " +
            "This product requires an entry age of 35.", result.EligibilityMessage);
    }

    [Theory]
    [InlineData(17, 20, "The second life is aged 17", "18–65 inclusive")]
    [InlineData(66, 20, "The second life is aged 66", "18–65 inclusive")]
    [InlineData(65, 21, "The second life would be aged 86", "maximum expiry age is 85")]
    public async Task IdentifiesSecondLifeAndApplicableLimit(int age, int term, string actual, string limit)
    {
        var request = Quick with { SecondLife = new(false, Quick.ProposedStartDate.AddYears(-age)), TermYears = term };
        var result = await new QuoteFixture().Price(request);
        Assert.Contains(actual, result.EligibilityMessage);
        Assert.Contains(limit, result.EligibilityMessage);
    }

    [Fact]
    public async Task ShowsTermAndCoverLimits()
    {
        var fixture = new QuoteFixture();
        var term = await fixture.Price(Quick with { TermYears = 4 });
        var cover = await fixture.Price(Quick with { LifeCoverGbp = 9000 });
        Assert.Contains("5–50 years", term.EligibilityMessage);
        Assert.Contains("£10,000 and £5,000,000", cover.EligibilityMessage);
    }
}
