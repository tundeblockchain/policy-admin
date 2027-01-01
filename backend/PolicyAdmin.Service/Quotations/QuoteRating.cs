using System.Data;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Rates;
using PolicyAdmin.Service.Simulations;

namespace PolicyAdmin.Service.Quotations;

internal static class QuoteRating
{
    internal static PremiumScenario CreateScenario(QuoteRequest request, LevelTermRequest lives,
        ProductVersion product)
    {
        var start = request.ProposedStartDate;
        RateLife Life(DateOnly birth, bool smoker) => new(LevelTermService.AgeAtLastBirthday(birth, start), smoker);
        SimulatedBenefit Cover(BenefitCode code, decimal amount) => new(code,
            CoverBandSelection.SelectBand(product.CoverBands, product.BandUpperLimitsGbp, amount), amount);

        List<SimulatedBenefit> benefits = [Cover(BenefitCode.Life, lives.LifeCoverGbp)];
        if (lives.CriticalIllness is { } code)
            benefits.Add(Cover(code, lives.CriticalIllnessGbp!.Value));
        return new(Guid.NewGuid(), start, Life(lives.FirstBirthDate, request.FirstLife.Smoker),
            lives.SecondBirthDate is { } birth ? Life(birth, request.SecondLife!.Smoker) : null,
            lives.TermYears, Enum.Parse<PaymentFrequency>(request.Frequency), benefits);
    }

    internal static async Task<SimulationOutcome> CalculatePremiumAsync(PremiumScenario scenario,
        QuotePricingConfiguration configuration, IQuoteTransaction tx)
    {
        var rateId = configuration.Rate.RateVersionId;
        var formulaId = configuration.Formula.FormulaVersionId;
        var productId = configuration.Product.ProductVersionId;
        var formula = SimulationMapping.ReadFormula(configuration.Formula);
        if (formula is null)
            return new(formulaId, rateId, SimulationFailure.InvalidFormula, null);

        // CreateRateKey normalises joint-life order. Never substitute a single-life row for a missing pair.
        var keys = scenario.Benefits.Select(scenario.CreateRateKey).ToArray();
        var rates = await tx.FetchRatesAsync(rateId, keys.Select(SimulationMapping.MapKey).ToArray());
        if (keys.Length != rates.Length)
            throw new DataException("Incomplete quotation rate lookup.");

        Dictionary<RateKey, decimal> table = [];
        for (var i = 0; i < keys.Length; i++)
        {
            if (rates[i].AnnualRate is not decimal rate)
                continue;
            if (rate == 0m && !configuration.Product.AllowZeroRates)
                return new(formulaId, rateId, SimulationFailure.InvalidRate, null);
            table.Add(keys[i], rate);
        }

        var basis = new SimulationBasis(formula, new SimulationRates(productId, rateId, table));
        if (!SimulationValidation.IsValidBasis(basis, productId))
            return new(formulaId, rateId, SimulationFailure.InvalidFormula, null);
        return PremiumSimulationService.CalculatePremium(scenario, basis);
    }
}
