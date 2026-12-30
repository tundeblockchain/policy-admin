using System.Globalization;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Service.Services;

internal sealed class CustomerRegistrationService : ICustomerRegistrationService
{
    // The persistence layer supplies a unique sequence value, never a client-selected number.
    public IndividualCustomer Register(long allocatedNumber, IndividualDetails details, SimulatedChecks checks)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(allocatedNumber);
        ArgumentNullException.ThrowIfNull(details);
        ArgumentNullException.ThrowIfNull(checks);
        ArgumentException.ThrowIfNullOrWhiteSpace(checks.IdentityStatus);
        ArgumentException.ThrowIfNullOrWhiteSpace(checks.ScreeningStatus);

        var reference = "CUS-" + allocatedNumber.ToString("D6", CultureInfo.InvariantCulture);
        return new IndividualCustomer(reference, details, checks);
    }

    // Split the period containing the move. Any later scheduled period keeps its original start.
    public AddressAmendment RecordMove(CustomerAddress current, PostalAddress replacement, AddressSource source,
        DateOnly effectiveFrom, string authenticatedUsername)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(authenticatedUsername);
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(replacement);
        if (effectiveFrom <= current.EffectiveFrom || effectiveFrom >= current.EffectiveUntilExclusive)
            throw new ArgumentOutOfRangeException(nameof(effectiveFrom));

        var previous = current with { EffectiveUntilExclusive = effectiveFrom };
        var next = current with { Address = replacement, Source = source, EffectiveFrom = effectiveFrom };
        var before = current.Address;
        AddressFieldChange[] fields =
        [
            new(nameof(PostalAddress.Line1), before.Line1, replacement.Line1),
            new(nameof(PostalAddress.Line2), before.Line2, replacement.Line2),
            new(nameof(PostalAddress.Town), before.Town, replacement.Town),
            new(nameof(PostalAddress.County), before.County, replacement.County),
            new(nameof(PostalAddress.Postcode), before.Postcode, replacement.Postcode),
            new(nameof(PostalAddress.Country), before.Country, replacement.Country)
        ];
        return new AddressAmendment(previous, next, authenticatedUsername,
            fields.Where(field => field.Before != field.After).ToArray());
    }
}
