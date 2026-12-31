using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Interfaces;

public interface ICustomerService
{
    Task<AccessResult<CustomerSummary[]>> SearchAsync(AccessActor actor, string? search, CancellationToken token);
    Task<AccessResult<CustomerRelationship[]>> FetchRelationshipsAsync(AccessActor actor, string reference, CancellationToken token);
    Task<AccessResult<CustomerSummary[]>> FindMatchingCustomersAsync(AccessActor actor, CustomerMatch request, CancellationToken token);
    Task<AccessResult<CustomerRecord>> FetchAsync(AccessActor actor, string reference, CancellationToken token);
    Task<AccessResult<CustomerReference>> RegisterAsync(AccessActor actor, RegistrationRequest request, CancellationToken token);
    Task<AccessOutcome> ChangeAddressAsync(AccessActor actor, string reference, AddressRequest request, CancellationToken token);
}
