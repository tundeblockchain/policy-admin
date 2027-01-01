using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Products;

namespace PolicyAdmin.Service.Publications;

internal sealed class QuoteConfigurationService(IPublicationRepository repository, ILevelTermService products)
    : IQuoteConfigurationService
{
    // Retained contracts are supplied only from a trusted, server-held quote or policy snapshot.
    public async Task<QuoteConfiguration?> SelectQuoteConfigurationAsync(DateOnly proposedStartDate, VersionUse use,
        QuoteConfiguration? retained, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (use is VersionUse.IssuedPolicy or VersionUse.UnchangedValidQuote)
            return retained;
        if (use != VersionUse.NewOrRecalculated)
            return null;

        var state = await repository.FetchPublicationStateAsync(token);
        return SelectPublishedConfiguration(state, proposedStartDate, products);
    }

    // New quotations already hold the publication lock. Select from that same snapshot.
    internal static QuoteConfiguration? SelectPublishedConfiguration(PublicationState state,
        DateOnly proposedStartDate, ILevelTermService selector)
    {
        var candidates = state.Products.Select(product => new LevelTermVersion(product.ProductVersionId,
            product.EffectiveFrom, product.EffectiveTo, product.Status == "Published",
            LevelTermConfiguration.FromVersion(product)));
        var selected = selector.SelectProductVersion(candidates, proposedStartDate, VersionUse.NewOrRecalculated);
        if (selected is null)
            return null;

        var product = state.Products.Single(item => item.ProductVersionId == selected.ProductVersionId);
        var rates = state.Rates.Where(rate => rate.Status == "Published" &&
            rate.ProductVersionId == selected.ProductVersionId && rate.EffectiveFrom <= proposedStartDate &&
            (rate.EffectiveTo is null || rate.EffectiveTo > proposedStartDate)).ToArray();
        if (rates.Length != 1 || !PublicationTimeline.IsWithinProduct(new(product, rates.Single())))
            return null;

        return new(product, rates.Single());
    }
}
