using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Quotations;

namespace PolicyAdmin.Service.Interfaces;

public interface IQuoteService
{
    Task<QuoteResult> CalculateQuoteAsync(AccessActor actor, QuoteRequest request, CancellationToken token);
}
