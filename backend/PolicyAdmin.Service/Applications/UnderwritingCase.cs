using System.Data;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Underwriting;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Simulations;
using static PolicyAdmin.Service.Applications.UnderwritingOperation;

namespace PolicyAdmin.Service.Applications;

internal sealed class UnderwritingCase
{
    internal Guid Submission { get; }
    internal UnderwritingActionRow[] Actions { get; }
    internal UnderwritingLife[] Lives { get; }
    internal EvidenceItem[] Evidence { get; }
    internal OfferEvaluation Pricing { get; }
    internal UnderwritingActionRow? Assignee { get; }
    internal string? AssignedUid => Assignee?.AssigneeUid ?? Assignee?.ActorUid;
    private readonly List<UnderwritingTermRow> conditions = [];
    private readonly UnderwritingActionRow[] files;
    internal UnderwritingActionRow? Presented { get; }
    internal bool Accepted { get; }
    internal int Revision { get; }

    internal UnderwritingCase(ApplicationRevisionRow[] history, UnderwritingActionRow[] actions,
        StoredQuote quote, MidpointRounding rounding, DateTimeOffset now, int validityDays, PremiumFormula? formula = null)
    {
        var current = history.MaxBy(r => r.Revision);
        if (current?.SubmissionId is not Guid id || id == Guid.Empty ||
            current.Lives.Any(l => !l.Declaration || !l.Consent))
            throw new DataException("Missing declared application.");

        Revision = actions.MaxBy(a => a.Revision)?.Revision ?? 0;
        Submission = id;
        Actions = actions.Where(a => a.SubmissionId == id).OrderByDescending(a => a.Revision).ToArray();
        Assignee = Actions.FirstOrDefault(a => a.Kind is (int)Claim or (int)Reassign);
        Presented = Actions.FirstOrDefault(a => a.Kind is (int)Offer or (int)Renew);
        // Received and carried evidence remains available to authorised reviewers across amendments.
        files = actions.Where(a => a.Kind == (int)Attach && a.RelatedRevision.HasValue).ToArray();
        Accepted = Actions.Any(a => a.Kind == (int)Accept);
        Evidence = EvidenceProjection.FetchEvidence(history, actions);

        // Decisions cannot be inherited from a superseded submission. Outstanding evidence can.
        List<UnderwritingLoadingRow> terms = [];
        Lives = current.Lives.Select(l => ResolveLife(l, terms)).ToArray();
        var resolved = Lives.Select(l => new CombinedLifeDecision(id, (LifePosition)l.Life,
            (AssessmentOutcome)l.Outcome, l.ManualReview ? AssessmentDisposition.ManualReview :
                AssessmentDisposition.Recorded, Evidence.Any(e => e.Life == l.Life), l.PendingApproval.HasValue));
        Pricing = OfferPricing.Evaluate(id, quote, resolved.ToArray(), terms.ToArray(), now, validityDays,
            rounding, conditions.ToArray(), formula);
    }

    private UnderwritingLife ResolveLife(ApplicationLifeRow life, List<UnderwritingLoadingRow> terms)
    {
        var decisions = Actions.Where(a => a.Life == life.Life).ToArray();
        var proposed = decisions.FirstOrDefault(a => a.Kind == (int)PendingDecision);
        var approved = decisions.Where(a => a.Kind == (int)Approve).Select(a => a.RelatedRevision).ToHashSet();
        var final = decisions.FirstOrDefault(a => a.Kind == (int)Decide ||
            a.Kind == (int)PendingDecision && approved.Contains(a.Revision));
        var pending = proposed != null && !approved.Contains(proposed.Revision) ? proposed.Revision : (int?)null;
        if (final is not null)
        {
            terms.AddRange(final.Loadings);
            conditions.AddRange(final.Terms ?? []);
        }
        if (life.Outcome is not int result || !Enum.IsDefined((AssessmentOutcome)result) ||
            life.Disposition is not int disposition || !Enum.IsDefined((AssessmentDisposition)disposition))
            throw new DataException("Invalid assessment.");

        return new(life.Life, final?.Outcome ?? result,
            final is null && disposition == (int)AssessmentDisposition.ManualReview, pending);
    }

    internal UnderwritingActionRow? Pending(int? revision) => revision.HasValue &&
        Lives.Any(l => l.PendingApproval == revision) ? Actions.Single(a => a.Revision == revision) : null;

    internal UnderwritingSummary Describe(UnderwritingAccess access, AccessSnapshot snapshot, int applicationRevision,
        DateTimeOffset now, bool active, DemoApprovals? demo = null)
    {
        var manager = access.Manage;
        var working = manager && active && Presented is null && !Accepted;
        var owner = working && AssignedUid == access.Uid && access.CanPropose;
        // A reassignment can leave different makers on the two lives of a joint submission.
        UnderwritingLife[] visible = manager ? Lives.Select(l => l with
        {
            CanApprove = working && !Evidence.Any(e => e.Life == l.Life) &&
                access.MayApprove(Pending(l.PendingApproval)?.ActorUid)
        }).ToArray() : [];
        var checker = visible.Any(l => l.CanApprove);
        var ready = owner && Pricing.AnnualGbp.HasValue && Pricing.ExpiresAt.HasValue && Evidence.Length == 0;
        var acceptance = active && access.Accept && !Accepted && Presented?.ExpiresAt > now &&
            Presented.AnnualGbp == Pricing.AnnualGbp && Pricing.AnnualGbp.HasValue && Evidence.Length == 0;

        var expired = Presented?.ExpiresAt <= now && active && !Accepted;
        var reassign = (working || expired) && AssignedUid != null && access.CanAssign && demo != null;
        string Display(string? uid) => UnderwritingAccess.DisplayName(snapshot, uid);
        // Scope before serialisation. Brokers see presented terms, never medical reasons or pricing previews.
        UnderwritingHistory[] history = manager ? Actions.Select(a => new UnderwritingHistory(a.Revision, a.Kind,
            a.Life, a.RelatedRevision, a.Reason, Display(a.ActorUid), a.DateModified, a.Outcome, a.Loadings,
            a.Terms ?? [], a.AssigneeUid == null ? null : Display(a.AssigneeUid))).ToArray() : [];
        return new(Revision, applicationRevision, true, manager, working && Assignee is null && access.CanPropose, owner,
            checker, owner && access.CanPropose, ready, acceptance, Accepted,
            manager && AssignedUid != null ? Display(AssignedUid) : null, manager ? Pricing.Decision : null,
            Presented?.AnnualGbp ?? (manager ? Pricing.AnnualGbp : null), Presented?.ExpiresAt,
            visible, manager ? Evidence : [], history)
        {
            CanRenew = expired && access.CanPropose && AssignedUid == access.Uid && Evidence.Length == 0 &&
                Pricing.ExpiresAt.HasValue && Pricing.AnnualGbp.HasValue && Pricing.AnnualGbp == Presented?.AnnualGbp,
            CanReassign = reassign,
            Assignees = reassign ? UnderwritingAccess.FetchAssignees(snapshot, demo!, AssignedUid) : [],
            Terms = manager || Presented != null ? conditions.ToArray() : [],
            Attachments = manager ? files.Select(a => new EvidenceAttachment(a.Revision,
                a.RelatedRevision!.Value, a.FileName!, a.MediaType!)).ToArray() : []
        };
    }
}
