using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests.Customers;

public sealed class CustomerRegistrationTests
{
    private readonly CustomerRegistrationService service = new();
    private static readonly CustomerAddress Original = new("CUS-000001", AddressUse.Residential,
        new PostalAddress("1 Example Road", "Flat 2", "Example Town", null, "ZZ1 1ZZ", "UK"),
        AddressSource.PostcodeLookup, new DateOnly(2025, 1, 1), null);

    [Theory]
    [InlineData(1, "CUS-000001")]
    [InlineData(1000001, "CUS-1000001")]
    public void RegistrationPreservesIndividualAndSimulatedResults(long number, string reference)
    {
        var details = new IndividualDetails(
            new PersonalDetails("Dr", "Alex", "Example", new DateOnly(1980, 4, 3), "British", "UK", "UK"),
            new EmploymentDetails("Designer", "Employed", "Example Ltd"),
            new ContactDetails("alex@example.test", null, null, "Email", false, null, false, false));
        var checks = new SimulatedChecks("Verified", "Review required");
        var customer = service.Register(number, details, checks);

        Assert.Equal(reference, customer.Reference);
        Assert.Equal(details, customer.Details);
        Assert.Equal(checks, customer.Checks);
    }

    [Fact]
    public void ManualMovePreservesCustomerAndHistoryAndIdentifiesOnlyChangedAddressFields()
    {
        var date = new DateOnly(2026, 4, 2);
        var address = Original.Address with { Line1 = "9 Example Road", Line2 = null };
        var move = service.RecordMove(Original, address, AddressSource.Manual, date, "staff@example.test");

        Assert.Equal(Original with { EffectiveUntilExclusive = date }, move.Previous);
        Assert.Equal(Original with { EffectiveFrom = date, Address = address, Source = AddressSource.Manual },
            move.Replacement);
        Assert.Equal("staff@example.test", move.ChangedBy);
        Assert.Equal(new AddressFieldChange("Line1", "1 Example Road", "9 Example Road"), move.Changes[0]);
        Assert.Equal(new AddressFieldChange("Line2", "Flat 2", null), move.Changes[1]);
        Assert.Equal(2, move.Changes.Count);
    }

    [Fact]
    public void MoveWithinExistingPeriodKeepsScheduledBoundary()
    {
        var period = Original with { EffectiveUntilExclusive = new DateOnly(2026, 1, 1), Use = AddressUse.Correspondence };
        var move = service.RecordMove(period, period.Address with { Town = "New Town" },
            AddressSource.Manual, new DateOnly(2025, 12, 31), "staff@example.test");

        Assert.Equal(period.EffectiveUntilExclusive, move.Replacement.EffectiveUntilExclusive);
        Assert.Equal(period.Use, move.Replacement.Use);
        Assert.Single(move.Changes);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(2)]
    public void CannotSplitOutsideTheSelectedPeriod(int days)
    {
        var period = Original with { EffectiveUntilExclusive = Original.EffectiveFrom.AddDays(2) };
        Assert.Throws<ArgumentOutOfRangeException>(() => service.RecordMove(period, period.Address,
            AddressSource.Manual, Original.EffectiveFrom.AddDays(days), "staff@example.test"));
    }

    [Fact]
    public void AddressChangeRequiresAnActor() =>
        Assert.Throws<ArgumentException>(() => service.RecordMove(Original, Original.Address,
            AddressSource.Manual, Original.EffectiveFrom.AddDays(2), " "));
}
