using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IQuoteRepository
{
    Task<T> ExecuteQuoteAsync<T>(Func<PublicationState, IQuoteTransaction, Task<T>> calculate,
        CancellationToken token);
    Task<T> ExecuteQuoteChangeAsync<T>(Func<PublicationState, IQuoteTransaction, Task<T>> change,
        CancellationToken token);
}
