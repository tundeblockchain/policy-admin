namespace PolicyAdmin.Repository.Models;

public sealed record CustomerFilter(string? BrokerageId, string? AssignedSubject);
public sealed record CustomerSummary(string Reference, string GivenNames, string Surname);
public sealed record CustomerRelationship(string Reference, string DisplayName, string[] Roles)
{
    // Npgsql reports text[] as System.Array when Dapper selects a constructor.
    private CustomerRelationship() : this(null!, null!, []) { }
}
public sealed record CustomerRecord(string Reference, IndividualDetails Details, SimulatedChecks Checks,
    CustomerAddress[] Addresses);

public sealed record RegistrationRequest(IndividualDetails Details, PostalAddress Address, DateOnly EffectiveFrom);
public sealed record AddressRequest(PostalAddress Address, DateOnly EffectiveFrom);
public sealed record CustomerReference(string Reference);
