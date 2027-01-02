using PolicyAdmin.Api.Tests.Quotations;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Simulations;
using PolicyAdmin.Service.Underwriting;
using Xunit;
using static PolicyAdmin.Service.Underwriting.OfferPricing;
using static PolicyAdmin.Service.Underwriting.UnderwritingBenefit;
using static PolicyAdmin.Service.Underwriting.UnderwritingTermKind;
using static PolicyAdmin.Service.Underwriting.LifePosition;

namespace PolicyAdmin.Api.Tests.Underwriting;

public sealed class OfferTermTests
{
    private static readonly Guid Submission = Guid.NewGuid();
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;
    private static readonly CombinedLifeDecision Excluded = new(Submission, First, AssessmentOutcome.Excluded,
        AssessmentDisposition.Recorded, false, false);

    private static UnderwritingTermRow Term(UnderwritingBenefit benefit, UnderwritingTermKind kind = Exclusion,
        LifePosition life = First) => new((int)life, (int)benefit, (int)kind, "Fictional terms");

    private static async Task<(StoredQuote Quote, PremiumFormula Formula)> CreateQuoteAsync(
        UnderwritingBenefit illness = CriticalIllnessAccelerated, bool joint = false, decimal minimum = 0m)
    {
        var fixture = new QuoteFixture();
        var scope = new CustomerFilter(null, null);
        fixture.AllowCustomer(scope, QuoteFixture.Customer, 35);
        fixture.AllowCustomer(scope, QuoteFixture.Other, 35);
        var formula = Assert.Single(fixture.Snapshot.Formulas);
        fixture.Snapshot.Formulas[0] = formula with
        {
            PolicyFeeGbp = 10m, MinimumAnnualGbp = minimum, Rounding = "ToEven",
            Benefits = [formula.Benefits[0] with { AnnualFeeGbp = 5m }, formula.Benefits[1] with
                { BenefitCode = illness.ToString() }]
        };
        fixture.ReturnRates(0.92002m, 2.4m);
        await fixture.Price(QuoteFixture.Full with
        {
            CriticalIllness = illness.ToString(), CriticalIllnessGbp = 50_000m,
            SecondLife = joint ? new(false, CustomerReference: QuoteFixture.Other) : null
        });
        Assert.NotNull(fixture.Saved);
        var pinned = FindFormula(fixture.Snapshot, fixture.Saved);
        Assert.NotNull(pinned);
        return (new(fixture.Saved, fixture.Covers, fixture.Lines, Now, null, null, null, []), pinned);
    }

    [Fact]
    public async Task RatingWithoutRemovalUsesUnroundedSubtotalBeforePolicyMinimum()
    {
        var rated = Excluded with { Outcome = AssessmentOutcome.Rated };
        var (quote, formula) = await CreateQuoteAsync(minimum: 400m);
        var charge = new UnderwritingLoadingRow((int)First, (int)Life, (int)LoadingKind.FixedGbp, 10m);
        // £365.005 + £10 is still below the £400 policy minimum.
        var result = Evaluate(Submission, quote, [rated], [charge], Now, 30, formula.Rounding, formula: formula);
        Assert.Equal(400m, result.AnnualGbp);

        (quote, formula) = await CreateQuoteAsync();
        // £365.005 + £0.01 rounds to £365.02 at the even midpoint.
        result = Evaluate(Submission, quote, [rated], [charge with { Amount = 0.01m }], Now, 30,
            formula.Rounding, formula: formula);
        Assert.Equal(365.02m, result.AnnualGbp);
    }

    [Theory]
    [InlineData(CriticalIllnessAccelerated)]
    [InlineData(CriticalIllnessAdditional)]
    public async Task RemovingOptionalBenefitRetainsLifeFeeAndPolicyFeeWithPinnedRounding(UnderwritingBenefit illness)
    {
        var (quote, formula) = await CreateQuoteAsync(illness);
        var terms = new[] { Term(illness, RemoveCriticalIllness) };
        var offer = Evaluate(Submission, quote, [Excluded], [], Now, 30, formula.Rounding, terms, formula);
        // Life £230.005 + life fee £5 + policy fee £10. The removed CI was £120.
        Assert.Equal(365m, quote.Quote.AnnualGbp);
        Assert.Equal(245m, offer.AnnualGbp);
        Assert.Equal(CombinedDecision.RevisedPremiumOffer, offer.Decision);
        Assert.Null(Evaluate(Submission, quote, [Excluded], [], Now, 30, formula.Rounding, terms).AnnualGbp);
        var changed = formula with { FormulaVersionId = Guid.NewGuid() };
        Assert.Null(Evaluate(Submission, quote, [Excluded], [], Now, 30, formula.Rounding, terms, changed).AnnualGbp);
        var stale = quote with { Quote = quote.Quote with { AnnualGbp = 100m } };
        Assert.Null(Evaluate(Submission, stale, [Excluded], [], Now, 30, formula.Rounding, terms, formula).AnnualGbp);
    }

    [Fact]
    public async Task JointRemovalRatesTheRetainedLifeAtFullPrecisionBeforeRounding()
    {
        var (quote, formula) = await CreateQuoteAsync(joint: true);
        var other = Excluded with { Life = Second, Outcome = AssessmentOutcome.Rated };
        var charge = new UnderwritingLoadingRow((int)Second, (int)Life, (int)LoadingKind.Percentage, 10m);
        var offer = Evaluate(Submission, quote, [Excluded, other], [charge], Now, 30, formula.Rounding,
            [Term(CriticalIllnessAccelerated, RemoveCriticalIllness)], formula);
        // £245.005 + 10% of £230.005 = £268.0055. Rounding the retained line early loses a penny.
        Assert.Equal(268.01m, offer.AnnualGbp);

        var standard = Excluded with { Outcome = AssessmentOutcome.Standard };
        var retained = Evaluate(Submission, quote, [standard, other], [charge], Now, 30,
            formula.Rounding, formula: formula);
        Assert.Equal(388.01m, retained.AnnualGbp);
    }

    [Fact]
    public async Task JointRemovalAppliesOnceAndCannotUndercutThePolicyMinimum()
    {
        var (quote, formula) = await CreateQuoteAsync(joint: true, minimum: 300m);
        var remove = Term(CriticalIllnessAccelerated, RemoveCriticalIllness);
        var second = Excluded with { Life = Second };
        var result = Evaluate(Submission, quote, [Excluded, second], [], Now, 30, formula.Rounding,
            [remove, remove with { Life = (int)Second }], formula);
        Assert.Equal(300m, result.AnnualGbp);
        var conflict = Term(CriticalIllnessAccelerated, Exclusion, Second);
        Assert.Null(Evaluate(Submission, quote, [second, Excluded], [], Now, 30, formula.Rounding,
            [remove, conflict], formula).AnnualGbp);
    }

    [Fact]
    public async Task IndividualExclusionsRetainPriceAndRemovalCannotLeaveChargesForMissingBenefit()
    {
        var (quote, formula) = await CreateQuoteAsync(joint: true);
        var other = Excluded with { Life = Second, Outcome = AssessmentOutcome.Rated };
        var charge = new UnderwritingLoadingRow((int)Second, (int)CriticalIllnessAccelerated, (int)LoadingKind.FixedGbp, 5m);
        var priced = Evaluate(Submission, quote, [Excluded, other], [charge], Now, 30, formula.Rounding,
            [Term(Life)], formula);
        Assert.Equal(quote.Quote.AnnualGbp + 5m, priced.AnnualGbp);
        Assert.Null(Evaluate(Submission, quote, [Excluded, other], [charge], Now, 30, formula.Rounding,
            [Term(CriticalIllnessAccelerated, RemoveCriticalIllness)], formula).AnnualGbp);
    }

    [Fact]
    public async Task InvalidOrMissingExclusionsNeverCreateAnOffer()
    {
        var (quote, formula) = await CreateQuoteAsync();
        var valid = Term(Life);
        UnderwritingTermRow[][] invalid = [[], [null!], [valid, valid], [Term(Life, RemoveCriticalIllness)],
            [Term(CriticalIllnessAdditional)], [valid with { Kind = 0 }], [valid with { Benefit = 0 }],
            [valid with { Reason = " " }], [valid with { Life = (int)Second }], [valid with { Reason = "A\nB" }]];
        foreach (var terms in invalid)
        {
            Assert.False(ValidTerms(quote, First, terms));
            Assert.Null(Evaluate(Submission, quote, [Excluded], [], Now, 30, formula.Rounding, terms, formula).AnnualGbp);
        }
        var standard = Excluded with { Outcome = AssessmentOutcome.Standard };
        Assert.Null(Evaluate(Submission, quote, [standard], [], Now, 30, formula.Rounding, [valid], formula).AnnualGbp);
    }
}
