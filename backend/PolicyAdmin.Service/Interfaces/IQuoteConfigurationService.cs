using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Publications;

namespace PolicyAdmin.Service.Interfaces;

public interface IQuoteConfigurationService
{
    Task<QuoteConfiguration?> SelectQuoteConfigurationAsync(DateOnly proposedStartDate, VersionUse use,
        QuoteConfiguration? retained, CancellationToken token);
}
