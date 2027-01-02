using System.Globalization;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Simulations;
using static PolicyAdmin.Service.Simulations.ExactPremiumMath;

namespace PolicyAdmin.Service.Underwriting;

// Stable persisted codes. Existing quote snapshots identify benefits by their exact names.
public enum UnderwritingBenefit { Life = 1, CriticalIllnessAccelerated = 2, CriticalIllnessAdditional = 3 }
public enum LoadingKind { Percentage = 1, FixedGbp = 2, PerThousandGbp = 3 }

internal sealed record OfferEvaluation(CombinedDecision Decision, decimal? AnnualGbp, DateTimeOffset? ExpiresAt);

internal static partial class OfferPricing
{
    private const decimal PercentPerUnit = 100m;
    private const decimal CoverUnitGbp = 1_000m;
    private const int PenceScale = 2;
    // PostgreSQL numeric(18,6) allows twelve whole digits. These are storage limits, not authority limits.
    private const int LoadingScale = 6;
    private const decimal LoadingExclusiveLimit = 1_000_000_000_000m;
    private static readonly OfferEvaluation Unresolved = new(CombinedDecision.Unresolved, null, null);

    internal static MidpointRounding? FindRounding(PublicationState state, QuoteRow quote) =>
        FindFormula(state, quote)?.Rounding;

    internal static PremiumFormula? FindFormula(PublicationState state, QuoteRow quote)
    {
        var matching = state.Formulas.Where(f => f.FormulaVersionId == quote.FormulaVersionId &&
            f.ProductVersionId == quote.ProductVersionId).Take(2).ToArray();
        return matching is [var formula] ? SimulationMapping.ReadFormula(formula) : null;
    }

    internal static OfferEvaluation Evaluate(Guid submissionId, StoredQuote quote, CombinedLifeDecision[] lives,
        UnderwritingLoadingRow[] loadings, DateTimeOffset now, int validityDays,
        MidpointRounding rounding = MidpointRounding.AwayFromZero,
        UnderwritingTermRow[]? terms = null, PremiumFormula? formula = null)
    {
        var basis = quote.Quote.SecondCustomerReference is null ? CoverBasis.Single : CoverBasis.JointFirstDeath;
        var decision = CombinedDecisionRules.CombineLifeDecisions(submissionId, basis, lives);
        if (decision is not (CombinedDecision.StandardOffer or CombinedDecision.RevisedPremiumOffer))
            return new(decision, null, null);
        if (validityDays <= 0 || !GbpPrecision.IsRepresentable(quote.Quote.AnnualGbp) ||
            formula != null && (formula.FormulaVersionId != quote.Quote.FormulaVersionId ||
            formula.ProductVersionId != quote.Quote.ProductVersionId || formula.Rounding != rounding ||
            !SimulationValidation.IsValidFormula(formula)) ||
            rounding is not (MidpointRounding.AwayFromZero or MidpointRounding.ToEven))
            return Unresolved;

        // Every rated life requires terms, and no loading can be attributed to a different life.
        var rated = lives.Where(l => l.Outcome == AssessmentOutcome.Rated).Select(l => l.Life).ToHashSet();
        if (loadings.Any(l => l is null) || !rated.SetEquals(loadings.Select(l => (LifePosition)l.Life)))
            return Unresolved;

        try
        {
            if (CalculateRetainedPremium(quote, lives, terms ?? [], loadings, formula, rounding) is not decimal annual)
                return Unresolved;

            foreach (var life in rated)
            {
                var charges = loadings.Where(l => l.Life == (int)life).ToArray();
                if (!ValidLoadings(quote, life, charges))
                    return Unresolved;
                foreach (var term in charges)
                    annual = Add(annual, CalculateLoading(quote, term));
            }
            if (formula is not null)
                annual = Math.Max(annual, formula.MinimumAnnualGbp);
            annual = decimal.Round(annual, PenceScale, rounding);
            if (!GbpPrecision.IsRepresentable(annual))
                return Unresolved;

            var expiry = now.ToUniversalTime().AddDays(validityDays);
            return new(decision, annual, expiry.AddTicks(-(expiry.Ticks % TimeSpan.TicksPerMicrosecond)));
        }
        catch (OverflowException)
        {
            return Unresolved;
        }
        catch (ArgumentOutOfRangeException)
        {
            return Unresolved;
        }
    }

    internal static bool ValidLoadings(StoredQuote quote, LifePosition life, UnderwritingLoadingRow[] loadings)
    {
        if (!Enum.IsDefined(life) || loadings.Length == 0 ||
            (life == LifePosition.Second && quote.Quote.SecondCustomerReference is null))
            return false;

        foreach (var row in loadings)
        {
            if (row is null || row.Life != (int)life || !Enum.IsDefined((UnderwritingBenefit)row.Benefit) ||
                !Enum.IsDefined((LoadingKind)row.Kind) || !ValidPrecision(row) || row.Amount <= 0)
                return false;
            var code = ((UnderwritingBenefit)row.Benefit).ToString();
            var covers = quote.Covers.Where(c => c.BenefitCode == code).ToArray();
            var benefits = quote.Benefits.Where(b => b.BenefitCode == code).ToArray();
            if (covers is not [{ CoverGbp: > 0 } cover] || benefits is not [{ BaseGbp: >= 0 } benefit] ||
                cover.ScenarioId != quote.Quote.QuoteId || benefit.ScenarioId != quote.Quote.QuoteId)
                return false;
        }
        return true;
    }

    private static bool ValidPrecision(UnderwritingLoadingRow row)
    {
        if (row.Amount >= LoadingExclusiveLimit || decimal.Round(row.Amount, LoadingScale) != row.Amount)
            return false;
        if ((LoadingKind)row.Kind == LoadingKind.FixedGbp)
            return GbpPrecision.IsRepresentable(row.Amount);

        // The checker must see exactly the term proposed, even at the storage precision boundary.
        var culture = CultureInfo.InvariantCulture;
        var wireValue = ((double)row.Amount).ToString("R", culture);
        return decimal.TryParse(wireValue, NumberStyles.Float, culture, out var value) && value == row.Amount;
    }

    private static decimal CalculateLoading(StoredQuote quote, UnderwritingLoadingRow term)
    {
        // Always use the pinned original base. Joint percentages never compound or include policy fees.
        var code = ((UnderwritingBenefit)term.Benefit).ToString();
        return (LoadingKind)term.Kind switch
        {
            LoadingKind.Percentage => Divide(Multiply(quote.Benefits.Single(b => b.BenefitCode == code).BaseGbp,
                term.Amount), PercentPerUnit),
            LoadingKind.FixedGbp => term.Amount,
            LoadingKind.PerThousandGbp => Divide(Multiply(quote.Covers.Single(c => c.BenefitCode == code).CoverGbp,
                term.Amount), CoverUnitGbp),
            _ => throw new ArgumentOutOfRangeException(nameof(term))
        };
    }
}
