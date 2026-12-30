using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

// Dapper maps named, typed columns. Reassemble the nested domain models at the repository boundary.
internal sealed record CustomerRow(
    string Reference, string Title, string GivenNames, string Surname, DateTime BirthDate,
    string Nationality, string CountryOfBirth, string CountryOfResidence, string? Occupation, string Status,
    string? Employer, string? Email, string? Mobile, string? Telephone, string? PreferredMethod,
    bool? MarketingEmail, bool? MarketingSms, bool? MarketingPhone, bool? MarketingPost,
    string IdentityStatus, string ScreeningStatus)
{
    public CustomerRecord ToRecord(CustomerAddress[] addresses) =>
        new(Reference, new IndividualDetails(
            new PersonalDetails(Title, GivenNames, Surname, DateOnly.FromDateTime(BirthDate), Nationality,
                CountryOfBirth, CountryOfResidence),
            new EmploymentDetails(Occupation, Status, Employer),
            new ContactDetails(Email, Mobile, Telephone, PreferredMethod, MarketingEmail, MarketingSms,
                MarketingPhone, MarketingPost)),
            new SimulatedChecks(IdentityStatus, ScreeningStatus), addresses);
}

internal sealed record AddressRow(string CustomerReference, string Use, string Source,
    string Line1, string? Line2, string Town, string? County, string Postcode, string Country,
    DateTime Starts, DateTime? Ends)
{
    public CustomerAddress ToAddress() =>
        new(CustomerReference, Enum.Parse<AddressUse>(Use), new PostalAddress(Line1, Line2, Town, County, Postcode, Country),
            Enum.Parse<AddressSource>(Source), DateOnly.FromDateTime(Starts),
            Ends.HasValue ? DateOnly.FromDateTime(Ends.Value) : null);
}
