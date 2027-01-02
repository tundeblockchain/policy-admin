using PolicyAdmin.Api.Tests.Quotations;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Underwriting;
using Xunit;
using static PolicyAdmin.Service.Underwriting.LoadingKind;
using static PolicyAdmin.Service.Underwriting.LifePosition;
using static PolicyAdmin.Service.Underwriting.OfferPricing;

namespace PolicyAdmin.Api.Tests.Underwriting;

public sealed class OfferPricingTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;
    private static readonly Guid Submission = Guid.NewGuid();
    private static readonly CombinedLifeDecision Rated = new(Submission, First, AssessmentOutcome.Rated,
        AssessmentDisposition.Recorded, false, false);
    private static readonly CombinedLifeDecision Other = Rated with { Life = Second };

    private static UnderwritingLoadingRow Term(LoadingKind kind, decimal amount, LifePosition life = First) =>
        new((int)life, (int)UnderwritingBenefit.Life, (int)kind, amount);

    private static async Task<StoredQuote> QuoteAsync(QuoteFixture fixture, bool joint = false)
    {
        var scope = new CustomerFilter(null, null);
        fixture.AllowCustomer(scope, QuoteFixture.Customer, 35);
        fixture.AllowCustomer(scope, QuoteFixture.Other, 35);
        fixture.ReturnRates(1m);
        var single = QuoteFixture.Full;
        await fixture.Price(joint ? single with { SecondLife = new(false, CustomerReference: QuoteFixture.Other) } : single);
        Assert.NotNull(fixture.Saved);
        return new(fixture.Saved, fixture.Covers, fixture.Lines, Now, null, null, null, []);
    }

    [Fact]
    public async Task StandardOfferKeepsQuoteAndConfiguredExpiry()
    {
        var quote = await QuoteAsync(new());
        var standard = Rated with { Outcome = AssessmentOutcome.Standard };
        var result = Evaluate(Submission, quote, [standard], [], Now, 30);
        Assert.Equal(CombinedDecision.StandardOffer, result.Decision);
        Assert.Equal(quote.Quote.AnnualGbp, result.AnnualGbp);
        Assert.Equal(Now.AddDays(30), result.ExpiresAt);
        Assert.Equal(Now.AddDays(1), Evaluate(Submission, quote, [standard], [], Now, 1).ExpiresAt);
        Assert.Null(Evaluate(Submission, quote, [standard], [], Now, 0).AnnualGbp);
        Assert.Null(Evaluate(Submission, quote, [standard], [Term(FixedGbp, 1m)], Now, 30).AnnualGbp);
    }

    [Fact]
    public async Task AddsJointPercentagesToOriginalBenefitAndOtherChargesOnce()
    {
        var quote = await QuoteAsync(new(), joint: true);
        // The policy fee is already included in the original annual price and attracts no percentage.
        quote = quote with { Quote = quote.Quote with { AnnualGbp = 260m } };
        UnderwritingLoadingRow[] terms = [Term(Percentage, 10m), Term(Percentage, 20m, Second),
            Term(FixedGbp, 5m), Term(PerThousandGbp, 0.04m, Second)];
        var offer = Evaluate(Submission, quote, [Rated, Other], terms, Now, 7);
        Assert.Equal(CombinedDecision.RevisedPremiumOffer, offer.Decision);
        // £260 + 30% of £250 + £5 fixed + 250 × £0.04.
        Assert.Equal(350m, offer.AnnualGbp);
        Assert.Equal(offer, Evaluate(Submission, quote, [Other, Rated], [.. terms.Reverse()], Now, 7));
        Assert.Null(Evaluate(Submission, quote, [Rated, Other], [terms[0]], Now, 7).AnnualGbp);
    }

    [Fact]
    public async Task UsesPinnedFormulaRoundingAfterAddingAllCharges()
    {
        var fixture = new QuoteFixture();
        var quote = await QuoteAsync(fixture);
        var original = Assert.Single(fixture.Snapshot.Formulas) with { Rounding = "ToEven" };
        var newer = original with { FormulaVersionId = Guid.NewGuid(), Rounding = "AwayFromZero" };
        var state = fixture.Snapshot with { Formulas = [newer, original] };
        var rounding = FindRounding(state, quote.Quote);
        Assert.Equal(MidpointRounding.ToEven, rounding);
        Assert.Null(FindRounding(state with { Formulas = [newer] }, quote.Quote));
        UnderwritingLoadingRow[] terms = [Term(Percentage, 0.001m), Term(PerThousandGbp, 0.00001m)];
        Assert.Equal(250m, Evaluate(Submission, quote, [Rated], terms, Now, 7, rounding.GetValueOrDefault()).AnnualGbp);
        Assert.Equal(250.01m, Evaluate(Submission, quote, [Rated], terms, Now, 7).AnnualGbp);
    }

    [Fact]
    public async Task RejectsUnrecognisedTermsAndUnrepresentablePrecision()
    {
        var quote = await QuoteAsync(new());
        var fixedTerm = Term(FixedGbp, 1m);
        UnderwritingLoadingRow[] invalid = [fixedTerm with { Benefit = (int)UnderwritingBenefit.CriticalIllnessAdditional },
            fixedTerm with { Benefit = 0 }, fixedTerm with { Kind = 0 }, Term(FixedGbp, 1m, Second),
            Term(Percentage, 0m), Term(FixedGbp, -1m), Term(FixedGbp, 0.001m),
            Term(PerThousandGbp, 0.0000001m), Term(Percentage, 1_000_000_000_000m)];
        foreach (var term in invalid)
        {
            Assert.False(ValidLoadings(quote, First, [term]));
            Assert.Null(Evaluate(Submission, quote, [Rated], [term], Now, 30).AnnualGbp);
        }
        Assert.True(ValidLoadings(quote, First, [Term(PerThousandGbp, 0.000001m)]));
        Assert.True(ValidLoadings(quote, First, [Term(Percentage, 999_999_999_999m)]));
        Assert.False(ValidLoadings(quote, First, [Term(Percentage, 999_999_999_999.999999m)]));
        Assert.False(ValidLoadings(quote, First, [Term(PerThousandGbp, 100_000_000_000.000001m)]));
        Assert.True(ValidLoadings(quote, First, [Term(FixedGbp, 0.01m)]));
    }

    [Fact]
    public async Task OutstandingEvidenceDoesNotGeneratePriceOrExpiry()
    {
        var quote = await QuoteAsync(new());
        var waiting = Rated with { EvidencePending = true };
        var offer = Evaluate(Submission, quote, [waiting], [Term(FixedGbp, 5m)], Now, 30);
        Assert.Equal(new OfferEvaluation(CombinedDecision.AwaitingUnderwriting, null, null), offer);
    }
}
