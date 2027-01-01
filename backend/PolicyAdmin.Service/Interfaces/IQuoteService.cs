using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Quotations;

namespace PolicyAdmin.Service.Interfaces;

public interface IQuoteService
{
    Task<QuoteResult> CalculateQuoteAsync(AccessActor actor, QuoteRequest request, CancellationToken token);
    Task<QuoteHistoryResult> FetchQuotesAsync(AccessActor actor, string[]? references, CancellationToken token,
        string? customerReference = null);
    Task<QuoteHistoryResult> ChangeQuoteAsync(AccessActor actor, string reference, QuoteCommand action,
        QuoteRequest? request, CancellationToken token);
}
