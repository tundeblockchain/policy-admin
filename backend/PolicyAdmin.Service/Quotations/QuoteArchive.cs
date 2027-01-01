using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Quotations;

internal static class QuoteArchive
{
    internal static QuoteRequest ReadInput(StoredQuote saved)
    {
        var row = saved.Quote;
        var life = saved.Covers.Single(c => c.BenefitCode == "Life");
        var critical = saved.Covers.SingleOrDefault(c => c.BenefitCode != "Life");
        // Linked quotes never expose the archived customer's birth date.
        static QuoteLife Life(bool smoker, DateOnly birth, string? customer) =>
            new(smoker, customer is null ? birth : null, customer);

        return new(row.FirstCustomerReference is null ? "Quick" : "Full", row.ProposedStartDate,
            Life(row.FirstSmoker, row.FirstBirthDate, row.FirstCustomerReference),
            row.TermYears, row.Frequency, life.CoverGbp,
            row.SecondBirthDate is { } birth ? Life(row.SecondSmoker!.Value, birth, row.SecondCustomerReference) : null,
            critical?.BenefitCode, critical?.CoverGbp);
    }

    internal static QuoteResponse ReadPrice(StoredQuote saved, bool showBreakdown, PublicationState state)
    {
        var row = saved.Quote;
        QuoteBreakdown? breakdown = null;
        if (showBreakdown)
        {
            var fee = state.Formulas.Single(f => f.FormulaVersionId == row.FormulaVersionId).PolicyFeeGbp;
            var benefits = saved.Benefits.Select(b =>
            {
                var cover = saved.Covers.Single(c => c.BenefitCode == b.BenefitCode);
                return new QuoteBenefit(b.BenefitCode, cover.CoverBand, cover.CoverGbp, b.AnnualRate, b.BaseGbp,
                    b.MedicalLoadingGbp, b.OccupationalLoadingGbp, b.FeeGbp, b.MinimumAdjustmentGbp, b.TotalGbp);
            });
            breakdown = new(fee, row.PolicyMinimumAdjustmentGbp, benefits.ToArray());
        }

        return new(row.Reference, row.AnnualGbp, row.RegularInstalmentGbp, row.LastInstalmentGbp, breakdown);
    }

    internal static async Task<QuoteResponse> CopyPriceAsync(StoredQuote source, QuoteRevision revision,
        string username, Repository.Interfaces.IQuoteTransaction tx, QuoteRelation relation)
    {
        var id = Guid.NewGuid();
        var reference = await QuoteSnapshot.AllocateReferenceAsync(tx);
        var row = source.Quote with { QuoteId = id, Reference = reference, ChangedBy = username };
        await tx.SaveQuoteAsync(row, source.Covers.Select(c => c with { ScenarioId = id }).ToArray(),
            source.Benefits.Select(b => b with { ScenarioId = id }).ToArray());
        // A copy preserves the original expiry, even if the configured validity has changed.
        await tx.SaveRevisionAsync(id, source.Quote.QuoteId, relation, revision.ExpiresAt, username);
        return revision.Quote with { Reference = reference };
    }
}
