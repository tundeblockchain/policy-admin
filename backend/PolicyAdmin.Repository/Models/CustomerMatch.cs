namespace PolicyAdmin.Repository.Models;

public sealed record CustomerMatch(string GivenNames, string Surname, DateOnly DateOfBirth,
    string Postcode, DateOnly EffectiveFrom);

public sealed record MatchFilter(CustomerFilter Scope, DateOnly? BirthDate, DateOnly EffectiveFrom, AddressUse Use);

public sealed record MatchCandidate(string Reference, string GivenNames, string Surname, string? Postcode);
