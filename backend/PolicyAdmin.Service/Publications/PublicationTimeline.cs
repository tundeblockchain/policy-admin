using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Publications;

internal static class PublicationTimeline
{
    public static bool IsWithinProduct(PublicationTarget target) =>
        target.Start >= target.Product.EffectiveFrom &&
        (target.Product.EffectiveTo is null || target.End <= target.Product.EffectiveTo);

    // The repository supplies one locked state. Null means the proposed timeline is ambiguous or invalid.
    public static PublicationClosure[]? PlanClosures(PublicationState state, PublicationTarget target) =>
        PlanClosures(state, target, out _);

    public static PublicationClosure[]? PlanClosures(PublicationState state, PublicationTarget target,
        out FormulaPublicationRow? previousFormula)
    {
        previousFormula = null;
        if (target.End <= target.Start)
            return null;
        if (target.Rate is not null && (target.Product.Status != "Published" || !IsWithinProduct(target)))
            return null;

        var candidates = target.Rate is null
            ? state.Products.Select(product => new PublicationTarget(product, null))
            : state.Rates.Where(rate => rate.ProductVersionId == target.Product.ProductVersionId)
                .Select(rate => new PublicationTarget(target.Product, rate));

        PublicationTarget? previous = null;
        foreach (var candidate in candidates)
        {
            if (candidate.Status != "Published" || candidate.End <= target.Start || target.End <= candidate.Start)
                continue;
            if (previous is not null || candidate.End != null || candidate.Start >= target.Start)
                return null;

            previous = candidate;
        }
        if (previous is null)
            return [];

        List<PublicationClosure> closures = [];
        if (!TryClose(state, previous, target.Start, closures))
            return null;

        if (previous.Rate is null)
        {
            // Replacing a product also limits every dependent publication for that product version.
            if (!FormulaTimeline.TryFindPredecessor(state, previous.Product.ProductVersionId, target.Start,
                null, out previousFormula))
                return null;

            var rates = state.Rates.Where(rate => rate.ProductVersionId == previous.Product.ProductVersionId &&
                rate.Status == "Published" && !(rate.EffectiveTo <= target.Start)).ToArray();
            if (rates.Length > 1)
                return null;
            if (rates.Length == 1 && !TryClose(state, new(previous.Product, rates.Single()), target.Start, closures))
                return null;
        }
        return closures.ToArray();
    }

    private static bool TryClose(PublicationState state, PublicationTarget previous,
        DateOnly start, List<PublicationClosure> closures)
    {
        if (previous.End is not null || previous.Start >= start)
            return false;

        var matches = state.Rows.Where(row => row.Status == "Published" &&
            row.ProductVersionId == previous.Product.ProductVersionId && row.RateVersionId == previous.Rate?.RateVersionId)
            .ToArray();
        if (matches.Length != 1)
            return false;

        var predecessor = matches.Single();
        closures.Add(new(predecessor.Id, predecessor.Revision, start));
        return true;
    }
}
