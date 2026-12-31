using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Policies;

public sealed class CustomerMatching
{
    public bool Name { get; init; } = true;
    public bool DateOfBirth { get; init; } = true;
    public bool Postcode { get; init; } = true;

    public void Validate()
    {
        if (!Name && !DateOfBirth && !Postcode)
            throw new InvalidOperationException("Enable at least one customer matching criterion.");
    }

    internal MatchFilter Filter(CustomerFilter scope, CustomerMatch request) =>
        new(scope, DateOfBirth ? request.DateOfBirth : null, request.EffectiveFrom, AddressUse.Residential);

    private static string Normalise(string value, string separator) =>
        string.Join(separator, value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static bool Same(string left, string right, string separator = " ") =>
        string.Equals(Normalise(left, separator), Normalise(right, separator), StringComparison.OrdinalIgnoreCase);

    internal bool Matches(CustomerMatch request, MatchCandidate row) =>
        (!Name || Same(request.GivenNames, row.GivenNames) && Same(request.Surname, row.Surname)) &&
        (!Postcode || row.Postcode is not null && Same(request.Postcode, row.Postcode, ""));
}
