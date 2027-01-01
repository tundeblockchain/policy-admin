using System.Globalization;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Quotations;

internal sealed partial class QuoteService
{
    private async Task<QuoteHistoryResult> RecordActionAsync(IQuoteTransaction tx, VisibleQuote source,
        QuoteStatus status, string username)
    {
        string? application = null;
        if (status == QuoteStatus.Converted)
        {
            var number = await tx.AllocateApplicationNumberAsync();
            application = "APP-" + number.ToString("D6", CultureInfo.InvariantCulture);
        }

        // Recheck at the transition boundary in case the pricing hold expired during the request.
        if (time.GetUtcNow() >= source.Revision.ExpiresAt)
            return QuoteHistoryResult.Invalid("InvalidAction");

        await tx.SaveActionAsync(source.Saved.Quote.QuoteId, status, application, username);
        return new(AccessOutcome.Allowed, [source.Revision with { Status = status, ApplicationReference = application }]);
    }

    private async Task<QuoteHistoryResult> CreateRevisionAsync(AccessActor actor, PublicationState state,
        IQuoteTransaction tx, QuoteAccess access, VisibleQuote source, QuoteRequest request, QuoteRelation relation,
        CancellationToken token)
    {
        if (!ValidRequest(request))
            return QuoteHistoryResult.Invalid("InvalidRequest");

        var previous = source.Revision;
        var now = time.GetUtcNow();
        var expires = previous.ExpiresAt;
        QuoteResponse price;
        if (source.InputsUnchanged && request == previous.Input && now < expires)
        {
            price = await QuoteArchive.CopyPriceAsync(source.Saved, previous, access.Username, tx, relation);
        }
        else
        {
            // A new calculation selects the configuration effective at the proposed start date.
            expires = QuoteValidity.CalculateExpiry(now, validityDays);
            var result = await CalculateLockedAsync(actor, request, state, tx, token,
                new(expires, source.Saved.Quote, relation));
            if (result.Data is null)
                return new(result.Outcome, Failure: result.Failure, EligibilityMessage: result.EligibilityMessage);

            price = result.Data;
        }

        var revision = relation == QuoteRelation.Duplicate ? 1 : previous.Revision + 1;
        return new(AccessOutcome.Allowed, [new(request, price, QuoteStatus.Calculated, expires, previous.Quote.Reference,
            null, revision)]);
    }
}
