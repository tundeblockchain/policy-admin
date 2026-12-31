using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IProductVersionRepository
{
    Task<IReadOnlyList<ProductVersion>> FetchProductVersionsAsync(CancellationToken token);

    Task<ProductVersion?> CreateProductDraftAsync(Func<AccessSnapshot, ProductVersion?> authorize,
        CancellationToken token);
}
