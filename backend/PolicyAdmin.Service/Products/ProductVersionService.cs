using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Products;

internal sealed class ProductVersionService(IProductVersionRepository repository) : IProductVersionService
{
    private static bool CanAccess(AccessActor actor, bool writing) =>
        actor.Profile.BrokerageId is null && AccessPolicy.ConsistentScope(actor.Profile.Roles, null) &&
        (actor.Profile.Permissions.Contains(AccessPolicy.ProductsManage) ||
            (!writing && actor.Profile.Permissions.Contains(AccessPolicy.RatesManage)));

    public async Task<AccessResult<ProductCatalog>> FetchProductVersionsAsync(AccessActor actor, CancellationToken token)
    {
        if (!CanAccess(actor, writing: false))
            return new(AccessOutcome.Forbidden);

        try
        {
            var versions = await repository.FetchProductVersionsAsync(token);
            return new(AccessOutcome.Allowed, new ProductCatalog(ProductDraft.CreateDefaults(), versions));
        }
        catch (Exception error) when (error is DbException or TimeoutException or DataException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }

    public async Task<AccessResult<ProductVersion>> CreateProductDraftAsync(AccessActor actor, ProductDraft draft,
        CancellationToken token)
    {
        if (!CanAccess(actor, writing: true))
            return new(AccessOutcome.Forbidden);
        if (!draft.IsValid())
            return new(AccessOutcome.Invalid);

        try
        {
            var version = await repository.CreateProductDraftAsync(state =>
            {
                var user = AccessPolicy.AuthorizedActor(state, actor.Subject, AccessPolicy.ProductsManage);
                return user is null ? null : draft.CreateVersion(user.Username);
            }, token);
            return version is null ? new(AccessOutcome.Forbidden) : new(AccessOutcome.Allowed, version);
        }
        catch (Exception error) when (error is DbException or TimeoutException or DataException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }
}
