using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IQuoteTransaction
{
    Task<CustomerRecord?> FetchCustomerAsync(CustomerFilter scope, string reference);
    Task<SimulationRate[]> FetchRatesAsync(Guid rateVersionId, SimulationKey[] keys);
    Task<long> AllocateQuotationNumberAsync();
    Task SaveQuoteAsync(QuoteRow quote, CoverRow[] covers, BreakdownRow[] benefits);
}
