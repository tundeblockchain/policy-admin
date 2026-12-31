using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface ICustomerRepository
{
    Task<CustomerSummary[]> SearchAsync(CustomerFilter filter, string search, CancellationToken token);
    Task<CustomerRelationship[]?> FetchRelationshipsAsync(CustomerFilter filter, string reference, CancellationToken token);
    Task<MatchCandidate[]> FetchMatchCandidatesAsync(MatchFilter filter, CancellationToken token);
    Task<CustomerRecord?> FetchAsync(CustomerFilter filter, string reference, CancellationToken token);

    Task<AccessResult<CustomerReference>> RegisterAsync(Func<AccessSnapshot, string?> authorize,
        Func<long, (IndividualCustomer, CustomerAddress)> register, CancellationToken token);

    Task<AccessOutcome> ChangeAddressAsync(Func<AccessSnapshot, string?> authorize, string reference,
        Func<CustomerAddress[], string, AddressAmendment?> amend, CancellationToken token);
}
