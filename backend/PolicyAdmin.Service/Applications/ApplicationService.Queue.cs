using System.Data;
using System.Data.Common;
using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Quotations;
using PolicyAdmin.Service.Underwriting;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Service.Applications;

public enum QueueFilter
{
    All = 1, Unassigned = 2, Assigned = 3, Mine = 4, Review = 5,
    Evidence = 6, Overdue = 7, Approval = 8, Completed = 9
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QueueRequest(int Page = 1, QueueFilter Filter = QueueFilter.All)
{
    internal bool Matches(QueueItem item) => Filter switch
    {
        QueueFilter.All => true,
        QueueFilter.Unassigned => item.AssignedTo == null && !item.Completed,
        QueueFilter.Assigned => item.AssignedTo != null && !item.Completed,
        QueueFilter.Mine => item.Mine && !item.Completed,
        QueueFilter.Review => item.Review,
        QueueFilter.Evidence => item.EvidenceCount > 0,
        QueueFilter.Overdue => item.OverdueCount > 0,
        QueueFilter.Approval => item.PendingApproval,
        QueueFilter.Completed => item.Completed,
        _ => false
    };
}

public sealed record UnderwritingQueue(int Page, bool HasMore, QueueItem[] Items);

public sealed record QueueItem(string QuoteReference, string ApplicationReference, string? AssignedTo,
    bool Mine, int EvidenceCount, int OverdueCount, bool PendingApproval, bool Completed, bool Review,
    CombinedDecision Decision, bool Accepted, bool Offered);

internal sealed partial class ApplicationService
{
    // Count only authorised matches and stop at the first item beyond the requested page.
    private const int QueuePageSize = 25;

    public async Task<AccessResult<UnderwritingQueue>> FetchUnderwritingQueueAsync(AccessActor actor,
        QueueRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var profile = actor.Profile;
        if (profile.BrokerageId != null || !profile.Permissions.Contains(AccessPolicy.UnderwritingManage) ||
            !profile.Permissions.Contains("medical.fetch") || !profile.Permissions.Contains(AccessPolicy.ApplicationsManage) ||
            !QuoteAccess.CanCalculate(actor, true))
            return new(Forbidden);
        if (request.Page < 1 || request.Page > int.MaxValue / QueuePageSize || !Enum.IsDefined(request.Filter))
            return new(Invalid);

        try
        {
            return await repository.ExecuteQuoteAsync((state, tx) =>
                FetchQueuePageAsync(state, tx, actor, request, token), token);
        }
        catch (Exception error) when (error is DataException or DbException or TimeoutException)
        {
            return new(Unavailable);
        }
    }

    private async Task<AccessResult<UnderwritingQueue>> FetchQueuePageAsync(PublicationState state,
        IQuoteTransaction tx, AccessActor actor, QueueRequest request, CancellationToken token)
    {
        var access = QuoteAccess.Resolve(state.Access, actor, true, AccessPolicy.ApplicationsManage);
        if (access is not { CanViewMedical: true } ||
            AccessPolicy.AuthorizedActor(state.Access, actor.Subject, AccessPolicy.UnderwritingManage) == null)
            return new(Forbidden);

        // Resolve both customers and current permissions before exposing any reference or count.
        var visible = await QuoteRegister.FetchVisibleAsync(actor, access with { ShowBreakdown = false }, state, tx, time);
        var conversions = visible.Where(q => q.Revision.Status == QuoteStatus.Converted &&
            q.Revision.ApplicationReference != null && q.Saved.Quote.FirstCustomerReference != null)
            .OrderByDescending(q => q.Revision.ApplicationReference!.Length)
            .ThenByDescending(q => q.Revision.ApplicationReference, StringComparer.Ordinal);

        var now = time.GetUtcNow();
        List<QueueItem> items = [];
        var skip = (request.Page - 1) * QueuePageSize;
        foreach (var entry in conversions)
        {
            token.ThrowIfCancellationRequested();
            var quote = entry.Saved.Quote;
            var draft = await tx.FetchApplicationDraftAsync(quote.QuoteId);
            if (draft == null || draft.ApplicationReference != entry.Revision.ApplicationReference ||
                draft.QuoteId != quote.QuoteId || draft.ExpiresAt <= now)
                continue;

            var revisions = await tx.FetchApplicationRevisionsAsync(quote.QuoteId);
            var current = revisions.MaxBy(r => r.Revision);
            if (current?.SubmissionId == null)
                continue;

            var manager = UnderwritingAccess.Resolve(actor, state.Access, access, entry.Saved, approvals ?? new());
            if (manager is not { Manage: true })
                return new(Forbidden);
            if (OfferPricing.FindFormula(state, quote) is not { } formula)
                throw new DataException("Missing formula for a submitted application.");

            var actions = await tx.FetchUnderwritingActionsAsync(quote.QuoteId);
            var work = new UnderwritingCase(revisions, actions, entry.Saved, formula.Rounding, now,
                settings.OfferValidityDays, formula);
            var summary = work.Describe(manager, state.Access, current.Revision, now, entry.InputsUnchanged);
            var referrals = ReferralWorklist.ProjectCurrentWork(revisions);
            var review = referrals.Any(item => summary.Lives.Any(l => l.Life == (int)item.Life &&
                (l.ManualReview || l.Outcome == (int)AssessmentOutcome.EvidenceRequired)));
            var decision = summary.Decision ?? CombinedDecision.Unresolved;
            var expired = work.Presented?.ExpiresAt <= now && !work.Accepted;
            var completed = work.Presented != null && !expired ||
                decision is CombinedDecision.Declined or CombinedDecision.Postponed;
            var today = DateOnly.FromDateTime(now.UtcDateTime);
            var item = new QueueItem(quote.Reference, draft.ApplicationReference, summary.AssignedTo,
                work.AssignedUid == actor.Subject, work.Evidence.Length,
                work.Evidence.Count(e => e.DueDate < today), work.Lives.Any(l => l.PendingApproval.HasValue),
                completed, review || expired || decision == CombinedDecision.Unresolved, decision, work.Accepted,
                work.Presented != null);
            if (!request.Matches(item))
                continue;
            if (skip > 0)
            {
                skip--;
                continue;
            }
            if (items.Count == QueuePageSize)
                return new(Allowed, new(request.Page, true, items.ToArray()));
            items.Add(item);
        }
        return new(Allowed, new(request.Page, false, items.ToArray()));
    }
}
