using System.Globalization;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Simulations;

namespace PolicyAdmin.Service.Quotations;

internal static class QuoteSnapshot
{
    internal static async Task<string> AllocateReferenceAsync(IQuoteTransaction tx)
    {
        var number = await tx.AllocateQuotationNumberAsync();
        return "QUO-" + number.ToString("D6", CultureInfo.InvariantCulture);
    }

    internal static async Task<QuoteResponse> SaveAsync(AccessActor actor, QuoteAccess access, IQuoteTransaction tx,
        QuoteRequest request, LevelTermRequest lives, PremiumScenario scenario, QuotePricingConfiguration configuration,
        PremiumBreakdown premium, QuoteOrigin origin)
    {
        var reference = await AllocateReferenceAsync(tx);
        var id = scenario.ScenarioId;
        var quote = new QuoteRow(id, reference, configuration.Product.ProductVersionId,
            configuration.Rate.RateVersionId, configuration.Formula.FormulaVersionId,
            origin.Parent is { } parent ? parent.BrokerageId : actor.Profile.BrokerageId,
            origin.Parent?.AssignedSubject ?? actor.Subject, request.FirstLife.CustomerReference,
            request.SecondLife?.CustomerReference, lives.ProposedStartDate, lives.FirstBirthDate,
            scenario.FirstLife.Smoker, lives.SecondBirthDate, scenario.SecondLife?.Smoker,
            lives.TermYears, scenario.Frequency.ToString(), premium.PolicyMinimumAdjustmentGbp, premium.AnnualGbp,
            premium.RegularInstalmentGbp, premium.LastInstalmentGbp, access.Username);
        var covers = scenario.Benefits.Select(b => new CoverRow(id, b.BenefitCode.ToString(), b.CoverBand, b.CoverGbp));
        var benefits = premium.Benefits.Select(b => new BreakdownRow(id, false, b.BenefitCode.ToString(),
            b.AnnualRate, b.BaseGbp, b.MedicalLoadingGbp, b.OccupationalLoadingGbp, b.FeeGbp,
            b.MinimumAdjustmentGbp, b.TotalGbp));
        await tx.SaveQuoteAsync(quote, covers.ToArray(), benefits.ToArray());
        await tx.SaveRevisionAsync(id, origin.Parent?.QuoteId, origin.Relation, origin.ExpiresAt, access.Username);

        // Retain the complete calculation even when the caller can see only the payable amounts.
        return new(reference, premium.AnnualGbp, premium.RegularInstalmentGbp, premium.LastInstalmentGbp,
            access.ShowBreakdown ? CreateBreakdown(scenario, premium) : null);
    }

    private static QuoteBreakdown CreateBreakdown(PremiumScenario scenario, PremiumBreakdown premium)
    {
        var benefits = premium.Benefits.Select(b =>
        {
            var cover = scenario.Benefits.Single(c => c.BenefitCode == b.BenefitCode);
            return new QuoteBenefit(b.BenefitCode.ToString(), cover.CoverBand, cover.CoverGbp, b.AnnualRate,
                b.BaseGbp, b.MedicalLoadingGbp, b.OccupationalLoadingGbp, b.FeeGbp, b.MinimumAdjustmentGbp, b.TotalGbp);
        });
        return new(premium.PolicyFeeGbp, premium.PolicyMinimumAdjustmentGbp, benefits.ToArray());
    }
}
