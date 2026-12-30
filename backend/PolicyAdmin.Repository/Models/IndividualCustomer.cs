namespace PolicyAdmin.Repository.Models;

public sealed record PersonalDetails(string Title, string GivenNames, string Surname, DateOnly DateOfBirth,
    string Nationality, string CountryOfBirth, string CountryOfResidence);

public sealed record EmploymentDetails(string? Occupation, string Status, string? Employer);

public sealed record ContactDetails(string? Email, string? Mobile, string? Telephone, string? PreferredMethod,
    bool? MarketingEmail, bool? MarketingSms, bool? MarketingPhone, bool? MarketingPost);

public sealed record IndividualDetails(PersonalDetails Personal, EmploymentDetails Employment, ContactDetails Contact);

public sealed record SimulatedChecks(string IdentityStatus, string ScreeningStatus);

public sealed record IndividualCustomer(string Reference, IndividualDetails Details, SimulatedChecks Checks);

public enum AddressUse { Residential, Correspondence }
public enum AddressSource { Manual, PostcodeLookup }

public sealed record PostalAddress(string Line1, string? Line2, string Town, string? County, string Postcode,
    string Country);

public sealed record CustomerAddress(string CustomerReference, AddressUse Use, PostalAddress Address,
    AddressSource Source, DateOnly EffectiveFrom, DateOnly? EffectiveUntilExclusive);

public sealed record AddressFieldChange(string Field, string? Before, string? After);

public sealed record AddressAmendment(CustomerAddress Previous, CustomerAddress Replacement, string ChangedBy,
    IReadOnlyList<AddressFieldChange> Changes);
