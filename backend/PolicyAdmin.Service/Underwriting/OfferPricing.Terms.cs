using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Simulations;
using static PolicyAdmin.Service.Simulations.ExactPremiumMath;

namespace PolicyAdmin.Service.Underwriting;

public enum UnderwritingTermKind { Exclusion = 1, RemoveCriticalIllness = 2 }

internal static partial class OfferPricing
{
    private const int MaxTermCharacters = 500;

    internal static bool ValidTerms(StoredQuote quote, LifePosition life, UnderwritingTermRow[] terms)
    {
        if (!Enum.IsDefined(life) || terms.Length == 0 ||
            life == LifePosition.Second && quote.Quote.SecondCustomerReference is null)
            return false;

        HashSet<UnderwritingBenefit> addressed = [];
        foreach (var term in terms)
        {
            if (term is null || term.Life != (int)life ||
                string.IsNullOrWhiteSpace(term.Reason) || term.Reason.Length > MaxTermCharacters ||
                term.Reason.Any(char.IsControl) || !Enum.IsDefined((UnderwritingTermKind)term.Kind))
                return false;

            var benefit = (UnderwritingBenefit)term.Benefit;
            if (!Enum.IsDefined(benefit) || !addressed.Add(benefit) || !Covered(quote, benefit) ||
                benefit == UnderwritingBenefit.Life && term.Kind == (int)UnderwritingTermKind.RemoveCriticalIllness)
                return false;
        }
        return Covered(quote, UnderwritingBenefit.Life);
    }

    private static bool Covered(StoredQuote quote, UnderwritingBenefit benefit)
    {
        var code = benefit.ToString();
        var covers = quote.Covers.Where(row => row.BenefitCode == code).ToArray();
        var lines = quote.Benefits.Where(row => row.BenefitCode == code).ToArray();
        return covers is [{ CoverGbp: > 0 } cover] && cover.ScenarioId == quote.Quote.QuoteId &&
            lines is [{ TotalGbp: >= 0 } line] && line.ScenarioId == quote.Quote.QuoteId;
    }

    private static decimal? CalculateRetainedPremium(StoredQuote quote, CombinedLifeDecision[] lives,
        UnderwritingTermRow[] terms, UnderwritingLoadingRow[] loadings, PremiumFormula? formula,
        MidpointRounding rounding)
    {
        var excluded = lives.Where(l => l.Outcome == AssessmentOutcome.Excluded).Select(l => l.Life).ToHashSet();
        if (terms.Any(t => t is null) || !excluded.SetEquals(terms.Select(t => (LifePosition)t.Life)))
            return null;

        foreach (var life in excluded)
            if (!ValidTerms(quote, life, terms.Where(t => t.Life == (int)life).ToArray()))
                return null;

        // An exclusion restricts what is covered but leaves the quoted benefit price intact.
        var removed = terms.Where(t => t.Kind == (int)UnderwritingTermKind.RemoveCriticalIllness)
            .Select(t => t.Benefit).Distinct().ToArray();
        if (removed.Length == 0 && (loadings.Length == 0 || formula == null))
            return quote.Quote.AnnualGbp;

        if (formula == null ||
            quote.Benefits.Any(line => !formula.Benefits.Any(t => t.BenefitCode.ToString() == line.BenefitCode)))
            return null;

        // Validate the retained and removed lines against the immutable quote before repricing.
        var subtotal = quote.Benefits.Aggregate(formula.AnnualFeeGbp, (sum, line) => Add(sum, line.TotalGbp));
        var quoted = Math.Max(subtotal, formula.MinimumAnnualGbp);
        if (decimal.Round(quoted, PenceScale, rounding) != quote.Quote.AnnualGbp)
            return null;

        // Loadings apply before the policy minimum and the final penny rounding.
        if (removed.Length == 0)
            return subtotal;

        // One joint policy has one optional CI benefit. Never charge for or exclude a removed benefit.
        if (removed is not [var benefit] || quote.Covers.Length != 2 || quote.Benefits.Length != 2 ||
            loadings.Any(l => l.Benefit == benefit) ||
            terms.Any(t => t.Benefit == benefit && t.Kind == (int)UnderwritingTermKind.Exclusion))
            return null;

        // Rebuild from the retained line, including its own fee and minimum, before applying the
        // policy minimum. Subtracting CI from an already rounded or minimum-adjusted annual is unsafe.
        var lifeLine = quote.Benefits.Single(b => b.BenefitCode == nameof(UnderwritingBenefit.Life));
        return Add(lifeLine.TotalGbp, formula.AnnualFeeGbp);
    }
}
