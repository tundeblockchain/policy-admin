using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Quotations;

internal sealed partial class QuoteService
{
    public Task<QuoteHistoryResult> FetchQuotesAsync(AccessActor actor, string[]? references, CancellationToken token,
        string? customerReference = null) =>
        ExecuteHistoryAsync(actor, false, async (state, tx, access) =>
        {
            if (customerReference is not null && QuoteAccess.Resolve(state.Access, actor, true) is null)
                return new(AccessOutcome.Forbidden);

            var records = await QuoteRegister.FetchVisibleAsync(actor, access, state, tx, time, customerReference);
            if (references is null)
                return new(AccessOutcome.Allowed, records.Select(r => r.Revision).ToArray());

            var indexed = records.ToDictionary(r => r.Revision.Quote.Reference, r => r.Revision);
            var ordered = QuoteComparison.SelectReferences(references, indexed.Keys);
            if (ordered is null)
                return QuoteHistoryResult.Invalid("InvalidSelection");

            return new(AccessOutcome.Allowed, ordered.Select(reference => indexed[reference]).ToArray());
        }, token);

    public Task<QuoteHistoryResult> ChangeQuoteAsync(AccessActor actor, string reference, string action,
        QuoteRequest? request, CancellationToken token) =>
        ExecuteHistoryAsync(actor, true, async (state, tx, access) =>
        {
            var records = await QuoteRegister.FetchVisibleAsync(actor, access, state, tx, time);
            var source = records.SingleOrDefault(r => r.Revision.Quote.Reference == reference);
            if (source is null)
                return new(AccessOutcome.Missing);

            var revision = source.Revision;
            var full = revision.Input.Kind == "Full";
            token.ThrowIfCancellationRequested();
            return action switch
            {
                "accept" when full && revision.Status == "Calculated" =>
                    await RecordActionAsync(tx, source, "Accepted", access.Username),
                "convert" when full && revision.Status == "Accepted" =>
                    await RecordActionAsync(tx, source, "Converted", access.Username),
                "duplicate" => await CreateRevisionAsync(actor, state, tx, access, source, revision.Input, "Duplicate", token),
                "reprice" when revision.Status == "Expired" =>
                    await CreateRevisionAsync(actor, state, tx, access, source, revision.Input, "Reprice", token),
                "revise" when revision.Status == "Calculated" && request is not null =>
                    await CreateRevisionAsync(actor, state, tx, access, source, request, "Revision", token),
                _ => QuoteHistoryResult.Invalid("InvalidAction")
            };
        }, token);

    private async Task<QuoteHistoryResult> ExecuteHistoryAsync(AccessActor actor, bool write,
        Func<PublicationState, IQuoteTransaction, QuoteAccess, Task<QuoteHistoryResult>> operation,
        CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!QuoteAccess.CanCalculate(actor, false))
            return new(AccessOutcome.Forbidden);

        async Task<QuoteHistoryResult> RunAsync(PublicationState state, IQuoteTransaction tx)
        {
            var access = QuoteAccess.Resolve(state.Access, actor, false);
            if (access is null)
                return new(AccessOutcome.Forbidden);

            return await operation(state, tx, access);
        }

        try
        {
            // Serialize changes before loading history, so competing users cannot convert the same revision.
            return write ? await repository.ExecuteQuoteChangeAsync(RunAsync, token)
                : await repository.ExecuteQuoteAsync(RunAsync, token);
        }
        catch (Exception error) when (error is DbException or DataException or TimeoutException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }
}
