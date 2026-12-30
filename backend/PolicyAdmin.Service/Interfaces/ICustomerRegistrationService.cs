using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Interfaces;

public interface ICustomerRegistrationService
{
    IndividualCustomer Register(long allocatedNumber, IndividualDetails details, SimulatedChecks checks);

    AddressAmendment RecordMove(CustomerAddress current, PostalAddress replacement, AddressSource source,
        DateOnly effectiveFrom, string authenticatedUsername);
}
