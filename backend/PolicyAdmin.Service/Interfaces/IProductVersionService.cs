using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;

namespace PolicyAdmin.Service.Interfaces;

public interface IProductVersionService
{
    Task<AccessResult<ProductCatalog>> FetchProductVersionsAsync(AccessActor actor, CancellationToken token);
    Task<AccessResult<ProductVersion>> CreateProductDraftAsync(AccessActor actor, ProductDraft draft,
        CancellationToken token);
}
