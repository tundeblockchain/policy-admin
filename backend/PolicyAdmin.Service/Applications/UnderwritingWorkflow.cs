using System.Data;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Quotations;
using PolicyAdmin.Service.Underwriting;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Service.Applications;

internal sealed class UnderwritingWorkflow(TimeProvider clock, ApplicationSettings settings, DemoApprovals demo)
{
    internal async Task<AccessResult<UnderwritingSummary>> ProcessAsync(IQuoteTransaction tx, QuoteAccess access,
        AccessActor actor, PublicationState state, VisibleQuote source, string reference,
        UnderwritingOperation operation, UnderwritingRequest input, CancellationToken token)
    {
        var user = UnderwritingAccess.Resolve(actor, state.Access, access, source.Saved, demo);
        if (user == null)
            return new(Forbidden);
        var quote = source.Saved.Quote;
        var draft = await tx.FetchApplicationDraftAsync(quote.QuoteId);
        if (draft is null || draft.QuoteId != quote.QuoteId || draft.ApplicationReference != reference)
            return new(Missing);

        var history = await tx.FetchApplicationRevisionsAsync(quote.QuoteId);
        var current = history.MaxBy(r => r.Revision);
        if (current?.SubmissionId == null)
        {
            // Only a completed submission may enter underwriting, even during an amendment.
            if (operation != UnderwritingOperation.Fetch)
                return new(Conflict);
            return new(Allowed, new(0, current?.Revision ?? 0, false, user.Manage, false, false, false,
                false, false, false, false, null, null, null, null, [], [], []));
        }

        var actions = await tx.FetchUnderwritingActionsAsync(quote.QuoteId);
        var now = clock.GetUtcNow();
        if (OfferPricing.FindFormula(state, quote) is not { } formula)
            return new(Conflict);
        var active = source.InputsUnchanged && now < draft.ExpiresAt;
        var rounding = formula.Rounding;
        var work = new UnderwritingCase(history, actions, source.Saved, rounding, now, settings.OfferValidityDays, formula);
        var summary = work.Describe(user, state.Access, current.Revision, now, active, demo);
        if (operation == UnderwritingOperation.Fetch)
            return new(Allowed, summary);
        if (!active)
            return new(Conflict);

        var change = UnderwritingCommands.Prepare(operation, input, work, summary, user, source.Saved, now);
        if (change.Data == null)
            return new(change.Outcome);

        token.ThrowIfCancellationRequested();
        now = clock.GetUtcNow();
        if (now >= draft.ExpiresAt || operation == UnderwritingOperation.Accept && now >= summary.ExpiresAt)
            return new(Conflict);

        // Read back the assigned revision and timestamp inside the same locked transaction.
        await tx.SaveUnderwritingActionAsync(quote.QuoteId, work.Revision, change.Data);
        var updated = await tx.FetchUnderwritingActionsAsync(quote.QuoteId);
        var saved = updated.MaxBy(a => a.Revision);
        if (saved == null || saved.Revision != work.Revision + 1 || saved.SubmissionId != current.SubmissionId ||
            saved.Kind != change.Data.Kind || saved.ActorUid != user.Uid)
            throw new DataException("Underwriting action was not persisted.");

        var result = new UnderwritingCase(history, updated, source.Saved, rounding, now, settings.OfferValidityDays, formula);
        return new(Allowed, result.Describe(user, state.Access, current.Revision, now, active, demo));
    }
}
