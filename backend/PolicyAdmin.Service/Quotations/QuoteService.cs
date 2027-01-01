using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Publications;
using PolicyAdmin.Service.Simulations;

namespace PolicyAdmin.Service.Quotations;

internal sealed partial class QuoteService(IQuoteRepository repository, ILevelTermService products,
    QuoteSettings? settings = null, TimeProvider? clock = null) : IQuoteService
{
    private readonly TimeProvider time = clock ?? TimeProvider.System;
    private readonly int validityDays = settings?.ValidityDays ?? QuoteValidity.DefaultValidityDays;

    public async Task<QuoteResult> CalculateQuoteAsync(AccessActor actor, QuoteRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!QuoteAccess.CanCalculate(actor, request.Kind == "Full"))
            return new(AccessOutcome.Forbidden);
        if (!ValidRequest(request))
            return QuoteResult.Invalid("InvalidRequest");

        try
        {
            return await repository.ExecuteQuoteAsync(
                (state, tx) => CalculateLockedAsync(actor, request, state, tx, token), token);
        }
        catch (Exception error) when (error is DbException or DataException or TimeoutException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }

    private static bool ValidRequest(QuoteRequest request)
    {
        bool ValidLife(QuoteLife life) => request.Kind switch
        {
            "Quick" => life.CustomerReference is null && life.DateOfBirth is DateOnly birth &&
                birth != default && birth < request.ProposedStartDate,
            "Full" => life.DateOfBirth is null && !string.IsNullOrWhiteSpace(life.CustomerReference) &&
                !life.CustomerReference.Any(char.IsControl),
            _ => false
        };

        return request.ProposedStartDate != default && request.ProposedStartDate != DateOnly.MaxValue &&
            request.FirstLife is not null && ValidLife(request.FirstLife) &&
            (request.SecondLife is null || ValidLife(request.SecondLife) &&
                (request.Kind == "Quick" || request.FirstLife.CustomerReference != request.SecondLife.CustomerReference)) &&
            request.Frequency is "Annual" or "Monthly" &&
            request.CriticalIllness is null or nameof(BenefitCode.CriticalIllnessAccelerated)
                or nameof(BenefitCode.CriticalIllnessAdditional);
    }

    private async Task<QuoteResult> CalculateLockedAsync(AccessActor actor, QuoteRequest request,
        PublicationState state, IQuoteTransaction tx, CancellationToken token, QuoteOrigin? origin = null)
    {
        var access = QuoteAccess.Resolve(state.Access, actor, request.Kind == "Full");
        if (access is null)
            return new(AccessOutcome.Forbidden);

        var lives = await ResolveLivesAsync(request, access.Scope, tx);
        if (lives is null)
            return new(AccessOutcome.Missing);

        // Staff and brokerage-wide viewers cannot add lives outside the original broker assignment.
        if (origin?.Parent is { BrokerageId: { } brokerage } parent && request.Kind == "Full" &&
            access.Scope != new CustomerFilter(brokerage, parent.AssignedSubject) &&
            await ResolveLivesAsync(request, new(brokerage, parent.AssignedSubject), tx) is null)
            return new(AccessOutcome.Missing);

        var start = request.ProposedStartDate;
        var selected = QuoteConfigurationService.SelectPublishedConfiguration(state, start, products);
        var periods = from row in state.FormulaRows
                      join version in state.Formulas on new { row.ProductVersionId, row.FormulaVersionId }
                          equals new { version.ProductVersionId, version.FormulaVersionId }
                      select new FormulaPeriod(version, row.EffectiveFrom, row.EffectiveTo, row.Status);
        var configuration = QuotePricingConfiguration.SelectForNewQuote(selected, periods, start);
        if (configuration is null)
            return QuoteResult.Invalid("MissingConfiguration");

        var product = configuration.Product;
        var limits = LevelTermConfiguration.FromVersion(product);
        var eligibility = products.EvaluateEligibility(limits, lives);
        if (eligibility.Failure is { } failure)
            return new(AccessOutcome.Invalid, Failure: failure.ToString(),
                EligibilityMessage: QuoteEligibility.Describe(failure, limits, lives));
        if (!CoverBandSelection.ValidLimits(product.CoverBands, product.BandUpperLimitsGbp))
            return QuoteResult.Invalid("MissingCoverBands");

        var scenario = QuoteRating.CreateScenario(request, lives, product);
        var outcome = await QuoteRating.CalculatePremiumAsync(scenario, configuration, tx);
        if (outcome.Premium is null)
            return QuoteResult.Invalid(outcome.Failure!.Value.ToString());

        token.ThrowIfCancellationRequested();
        var saved = await QuoteSnapshot.SaveAsync(actor, access, tx, request, lives, scenario, configuration,
            outcome.Premium, origin ?? new(QuoteValidity.CalculateExpiry(time.GetUtcNow(), validityDays)));
        return new(AccessOutcome.Allowed, saved);
    }

    private static async Task<LevelTermRequest?> ResolveLivesAsync(QuoteRequest request, CustomerFilter? scope,
        IQuoteTransaction tx)
    {
        var first = request.FirstLife.DateOfBirth;
        var second = request.SecondLife?.DateOfBirth;
        if (scope is not null)
        {
            // Resolve both references under identical brokerage restrictions and lock in stable order.
            var references = new[] { request.FirstLife.CustomerReference!, request.SecondLife?.CustomerReference };
            foreach (var reference in references.OfType<string>().Order(StringComparer.Ordinal))
            {
                var customer = await tx.FetchCustomerAsync(scope, reference);
                if (customer is null || customer.Reference != reference)
                    return null;
                if (reference == references[0])
                    first = customer.Details.Personal.DateOfBirth;
                else
                    second = customer.Details.Personal.DateOfBirth;
            }
        }

        var basis = request.SecondLife is null ? CoverBasis.Single : CoverBasis.JointFirstDeath;
        var illness = request.CriticalIllness is { } code ? Enum.Parse<BenefitCode>(code) : (BenefitCode?)null;
        return new(request.ProposedStartDate, basis, first!.Value, second, request.TermYears,
            request.LifeCoverGbp, illness, request.CriticalIllnessGbp);
    }
}
