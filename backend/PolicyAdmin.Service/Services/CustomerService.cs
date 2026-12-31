using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Services;

internal sealed class CustomerService(ICustomerRepository repository, ICustomerRegistrationService registration,
    CustomerMatching matching)
    : ICustomerService
{
    private static CustomerFilter? Scope(AccessActor actor)
    {
        var profile = actor.Profile;
        if (!profile.Permissions.Contains("customers.fetch") ||
            !AccessPolicy.ConsistentScope(profile.Roles, profile.BrokerageId))
            return null;

        if (profile.BrokerageId is null)
            return new(null, null);

        if (BrokerScope.Resolve(actor.Subject, profile) is null)
            return null;

        return new(profile.BrokerageId, profile.Permissions.Contains("brokerage.viewAll") ? null : actor.Subject);
    }

    public async Task<AccessResult<CustomerSummary[]>> SearchAsync(AccessActor actor, string? search, CancellationToken token)
    {
        var scope = Scope(actor);
        if (scope is null)
            return new(AccessOutcome.Forbidden);
        if (search?.Contains('\0') == true)
            return new(AccessOutcome.Invalid);

        return new(AccessOutcome.Allowed, await repository.SearchAsync(scope, search?.Trim() ?? "", token));
    }

    public async Task<AccessResult<CustomerSummary[]>> FindMatchingCustomersAsync(AccessActor actor, CustomerMatch request,
        CancellationToken token)
    {
        var scope = Scope(actor);
        if (scope is null)
            return new(AccessOutcome.Forbidden);
        if (!Present(request.GivenNames, request.Surname, request.Postcode) ||
            request.DateOfBirth == default || request.EffectiveFrom == default)
            return new(AccessOutcome.Invalid);

        var candidates = await repository.FetchMatchCandidatesAsync(matching.Filter(scope, request), token);
        return new(AccessOutcome.Allowed, candidates.Where(row => matching.Matches(request, row))
            .Select(row => new CustomerSummary(row.Reference, row.GivenNames, row.Surname)).ToArray());
    }

    public async Task<AccessResult<CustomerRecord>> FetchAsync(AccessActor actor, string reference, CancellationToken token)
    {
        var scope = Scope(actor);
        if (scope is null)
            return new(AccessOutcome.Forbidden);

        var customer = await repository.FetchAsync(scope, reference, token);
        return customer is null ? new(AccessOutcome.Missing) : new(AccessOutcome.Allowed, customer);
    }

    public async Task<AccessResult<CustomerRelationship[]>> FetchRelationshipsAsync(
        AccessActor actor, string reference, CancellationToken token)
    {
        var scope = Scope(actor);
        if (scope is null)
            return new(AccessOutcome.Forbidden);

        var related = await repository.FetchRelationshipsAsync(scope, reference, token);
        return related is null ? new(AccessOutcome.Missing) : new(AccessOutcome.Allowed, related);
    }

    private static bool CanEdit(AccessActor actor) =>
        actor.Profile.BrokerageId is null && actor.Profile.Permissions.Contains("customers.fetch") &&
        actor.Profile.Permissions.Contains("customers.edit") &&
        AccessPolicy.ConsistentScope(actor.Profile.Roles, null);

    private static string? Editor(AccessSnapshot snapshot, AccessActor actor) =>
        AccessPolicy.AuthorizedActor(snapshot, actor.Subject, "customers.fetch") is null
            ? null : AccessPolicy.AuthorizedActor(snapshot, actor.Subject, "customers.edit")?.Username;

    public Task<AccessResult<CustomerReference>> RegisterAsync(AccessActor actor, RegistrationRequest request,
        CancellationToken token)
    {
        if (!CanEdit(actor))
            return Task.FromResult(new AccessResult<CustomerReference>(AccessOutcome.Forbidden));

        if (!ValidAddress(request.Address, request.EffectiveFrom) || !ValidDetails(request.Details))
            return Task.FromResult(new AccessResult<CustomerReference>(AccessOutcome.Invalid));

        return repository.RegisterAsync(snapshot => Editor(snapshot, actor),
            number =>
            {
                var customer = registration.Register(number, request.Details, new SimulatedChecks("Simulated", "Simulated"));
                var initial = new CustomerAddress(customer.Reference, AddressUse.Residential, request.Address,
                    AddressSource.Manual, request.EffectiveFrom, null);
                return (customer, initial);
            }, token);
    }

    public Task<AccessOutcome> ChangeAddressAsync(AccessActor actor, string reference, AddressRequest request, CancellationToken token)
    {
        if (!CanEdit(actor))
            return Task.FromResult(AccessOutcome.Forbidden);
        if (!ValidAddress(request.Address, request.EffectiveFrom))
            return Task.FromResult(AccessOutcome.Invalid);

        return repository.ChangeAddressAsync(snapshot => Editor(snapshot, actor), reference, (addresses, editor) =>
        {
            var prior = addresses.SingleOrDefault(a => a.Use == AddressUse.Residential &&
                a.EffectiveFrom < request.EffectiveFrom &&
                (a.EffectiveUntilExclusive is null || request.EffectiveFrom < a.EffectiveUntilExclusive));
            return prior is null ? null : registration.RecordMove(prior, request.Address,
                AddressSource.Manual, request.EffectiveFrom, editor);
        }, token);
    }

    private static bool ValidDetails(IndividualDetails? details)
    {
        if (details is not { Personal: { } personal, Employment: { } employment, Contact: { } contact })
            return false;

        return personal.DateOfBirth != default && Present(personal.Title, personal.GivenNames, personal.Surname,
            personal.Nationality, personal.CountryOfBirth, personal.CountryOfResidence, employment.Status) &&
            ValidOptional(employment.Occupation, employment.Employer, contact.Email, contact.Mobile,
                contact.Telephone, contact.PreferredMethod);
    }

    private static bool ValidAddress(PostalAddress? address, DateOnly effectiveFrom) =>
        address is not null && effectiveFrom != default &&
        Present(address.Line1, address.Town, address.Postcode, address.Country) && ValidOptional(address.Line2, address.County);

    private static bool ValidOptional(params string?[] values) =>
        values.All(value => value?.Contains('\0') != true);

    private static bool Present(params string[] values) =>
        values.All(value => !string.IsNullOrWhiteSpace(value) && !value.Contains('\0'));
}
