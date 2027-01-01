using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Publications;

namespace PolicyAdmin.Service.Quotations;

internal sealed record QuotePricingConfiguration(ProductVersion Product, RateVersionSummary Rate, FormulaVersion Formula)
{
    // Use the server-selected product and rates for this start date. A retained quote keeps its original
    // three versions and must never pass through new-quote selection.
    public static QuotePricingConfiguration? SelectForNewQuote(QuoteConfiguration? selected,
        IEnumerable<FormulaPeriod> formulas, DateOnly proposedStartDate)
    {
        if (selected is null)
            return null;

        var (product, rate) = selected;
        if (product.Status != "Published" || rate.Status != "Published" ||
            rate.ProductVersionId != product.ProductVersionId ||
            !PublicationTimeline.IsWithinProduct(new(product, rate)) ||
            proposedStartDate < rate.EffectiveFrom || proposedStartDate >= rate.EffectiveTo)
            return null;

        var formula = FormulaTimeline.SelectFormulaPeriod(formulas, product.ProductVersionId, proposedStartDate);
        // A product replacement must also close its formula before the snapshot is safe to price.
        if (formula is null || formula.EffectiveFrom < product.EffectiveFrom ||
            (product.EffectiveTo is not null && !(formula.EffectiveTo <= product.EffectiveTo)))
            return null;

        return new(product, rate, formula.Formula);
    }
}
