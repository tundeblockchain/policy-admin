using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Underwriting;
using static PolicyAdmin.Service.Applications.UnderwritingOperation;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Service.Applications;

internal static class UnderwritingCommands
{
    private const int MaxReasonCharacters = 500;

    internal static AccessResult<UnderwritingActionRow> Prepare(UnderwritingOperation operation,
        UnderwritingRequest input, UnderwritingCase work, UnderwritingSummary summary,
        UnderwritingAccess actor, StoredQuote quote, DateTimeOffset now)
    {
        if (input.Revision == null || input.ApplicationRevision == null)
            return new(Invalid);
        if (input.ApplicationRevision != summary.ApplicationRevision || input.Revision != summary.Revision)
            return new(Conflict);
        if (operation is Accept ? !actor.Accept : !actor.Manage)
            return new(Forbidden);
        if (summary.Accepted || operation is not (Accept or Reassign or Renew) && work.Presented != null)
            return new(Conflict);

        var reason = input.Reason?.Trim();
        var hasReason = !string.IsNullOrWhiteSpace(reason) && reason.Length <= MaxReasonCharacters &&
            !reason.Any(char.IsControl);
        var action = new UnderwritingActionRow(0, work.Submission, (int)operation, null, null, null,
            null, null, null, null, null, actor.Username, default, [], actor.Uid);
        var plain = new UnderwritingRequest(input.Revision, input.ApplicationRevision);
        switch (operation)
        {
            case Reassign:
                if (!summary.CanReassign)
                    return new(Forbidden);
                if (!hasReason || input != plain with { Reason = input.Reason, AssigneeUid = input.AssigneeUid } ||
                    !summary.Assignees.Any(a => a.Uid == input.AssigneeUid))
                    return new(Invalid);
                return new(Allowed, action with { AssigneeUid = input.AssigneeUid, Reason = reason });
            case Renew:
                if (!hasReason || input != plain with { Reason = input.Reason })
                    return new(Invalid);
                // Never let the operator supply replacement prices, dates or prior consent.
                if (!summary.CanRenew)
                    return new(Conflict);
                return new(Allowed, action with { RelatedRevision = work.Presented!.Revision,
                    AnnualGbp = work.Presented.AnnualGbp, ExpiresAt = work.Pricing.ExpiresAt, Reason = reason });
            case Attach:
                if (!summary.CanWork)
                    return new(Forbidden);
                if (input != plain with { RelatedRevision = input.RelatedRevision, Content = input.Content,
                    FileName = input.FileName, MediaType = input.MediaType } ||
                    !EvidenceFile.Valid(input.FileName, input.MediaType, input.Content))
                    return new(Invalid);
                var target = work.Evidence.SingleOrDefault(e => e.Revision == input.RelatedRevision);
                if (target is not { NeedsReview: false })
                    return new(Conflict);
                return new(Allowed, action with { Life = target.Life, RelatedRevision = target.Revision,
                    FileName = input.FileName, MediaType = input.MediaType, Content = input.Content });
            case Claim:
                if (!actor.CanPropose)
                    return new(Forbidden);
                if (input != plain)
                    return new(Invalid);
                return summary.CanClaim ? new(Allowed, action) : new(Conflict);
            case Offer:
                if (input != plain)
                    return new(Invalid);
                if (!summary.CanWork)
                    return new(Forbidden);
                return summary.CanOffer ? new(Allowed, action with
                {
                    AnnualGbp = work.Pricing.AnnualGbp, ExpiresAt = work.Pricing.ExpiresAt
                }) : new(Conflict);
            case Accept:
                if (input != plain with { Consent = true })
                    return new(Invalid);
                return summary.CanAccept ? new(Allowed, action with { RelatedRevision = work.Presented!.Revision })
                    : new(Conflict);
            case Approve:
                if (!hasReason || input != plain with { Reason = input.Reason, RelatedRevision = input.RelatedRevision })
                    return new(Invalid);
                if (work.Pending(input.RelatedRevision) is not { } pending)
                    return new(Conflict);
                if (!summary.CanApprove || !actor.MayApprove(pending.ActorUid))
                    return new(Forbidden);
                if (work.Evidence.Any(e => e.Life == pending.Life))
                    return new(Conflict);
                return new(Allowed, action with { Life = pending.Life, RelatedRevision = pending.Revision, Reason = reason });
        }

        if (!summary.CanWork)
            return new(Forbidden);
        if (!hasReason)
            return new(Invalid);

        var life = work.Lives.SingleOrDefault(l => l.Life == input.Life);
        if (operation == Decide)
        {
            if (!summary.CanDecide)
                return new(Forbidden);
            if (life == null || input.Outcome is not int outcome ||
                (AssessmentOutcome)outcome is not (AssessmentOutcome.Standard or AssessmentOutcome.Rated or
                    AssessmentOutcome.Excluded or AssessmentOutcome.Declined or AssessmentOutcome.Postponed) ||
                input != plain with { Life = input.Life, Reason = input.Reason, Loadings = input.Loadings,
                    Outcome = outcome, Terms = input.Terms })
                return new(Invalid);
            if (life.PendingApproval.HasValue || work.Evidence.Any(e => e.Life == life.Life))
                return new(Conflict);

            var terms = input.Loadings ?? [];
            if (terms.Any(t => t is null) || ((AssessmentOutcome)outcome == AssessmentOutcome.Rated
                ? !OfferPricing.ValidLoadings(quote, (LifePosition)life.Life, terms) : terms.Length != 0))
                return new(Invalid);

            // Persist escalation at proposal time. A future grant cannot self-approve a proposal.
            var conditions = input.Terms ?? [];
            if (conditions.Any(c => c is null) || ((AssessmentOutcome)outcome == AssessmentOutcome.Excluded
                ? !OfferPricing.ValidTerms(quote, (LifePosition)life.Life, conditions) : conditions.Length != 0))
                return new(Invalid);
            var rated = work.Actions.Any(a => a.Life == life.Life && (a.Loadings.Length > 0 || a.Terms?.Length > 0));
            var kind = actor.RequiresApproval(life, outcome, rated) ? PendingDecision : Decide;
            return new(Allowed, action with { Kind = (int)kind, Life = life.Life, Outcome = outcome,
                Reason = reason, Loadings = terms, Terms = conditions });
        }
        if (operation == Request)
        {
            if (life?.PendingApproval != null)
                return new(Conflict);
            if (life == null || input.Category is not { } category || !Enum.IsDefined(category) ||
                input.DueDate is not DateOnly due || due < DateOnly.FromDateTime(now.UtcDateTime) ||
                input != plain with { Life = input.Life, Category = category, DueDate = due, Reason = input.Reason })
                return new(Invalid);
            return new(Allowed, action with { Life = life.Life, Category = (int)category, DueDate = due, Reason = reason });
        }
        if (operation is not (Review or Remind or Receive) || input.RelatedRevision is null ||
            input != plain with { Reason = input.Reason, RelatedRevision = input.RelatedRevision })
            return new(Invalid);

        var request = work.Evidence.SingleOrDefault(e => e.Revision == input.RelatedRevision);
        if (request == null || request.NeedsReview != (operation == Review))
            return new(Conflict);
        return new(Allowed, action with { Life = request.Life, RelatedRevision = request.Revision, Reason = reason });
    }
}
