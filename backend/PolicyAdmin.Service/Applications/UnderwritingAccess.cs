using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Quotations;
using PolicyAdmin.Service.Underwriting;
using static PolicyAdmin.Service.Policies.ApprovalTransaction;

namespace PolicyAdmin.Service.Applications;

internal sealed record UnderwritingAccess(string Uid, string Username, bool Manage, bool Accept,
    AuthorityActor? Authority, decimal Exposure)
{
    internal static UnderwritingAccess? Resolve(AccessActor actor, AccessSnapshot snapshot, QuoteAccess access,
        StoredQuote quote, DemoApprovals demo)
    {
        var user = snapshot.Users.Single(u => u.Uid == actor.Subject);
        // Never allow a grant received after authentication to widen the in-flight request.
        bool Has(string permission) => actor.Profile.Permissions.Contains(permission) &&
            snapshot.Roles.Any(r => user.Roles.Contains(r.Name) && r.Permissions.Contains(permission));
        var manage = access.CanViewMedical && user.BrokerageId is null && Has(AccessPolicy.UnderwritingManage);
        var accept = Has(AccessPolicy.OffersAccept);
        if (!manage && !accept)
            return null;

        var authority = manage && Has(DemoApprovals.Fetch) ? demo.Resolve(snapshot, actor.Subject) : null;
        if (authority is not null)
            authority = authority with
            {
                MaySubmit = Has(DemoApprovals.Submit) ? authority.MaySubmit : new HashSet<ApprovalTransaction>(),
                MayApprove = Has(DemoApprovals.Approve) ? authority.MayApprove : new HashSet<ApprovalTransaction>()
            };

        // The same insured benefit pays once on a joint first-death policy.
        return new(actor.Subject, access.Username, manage, accept, authority, quote.Covers.Sum(c => c.CoverGbp));
    }

    internal bool CanPropose => Manage && Exposure > 0 && Authority is { IsHuman: true, UnderwritingLimit: >= 0 } &&
        Authority.MaySubmit.Contains(UnderwritingDecision);

    internal bool CanAssign => Manage && Authority is { IsHuman: true, UnderwritingLimit: >= 0 } &&
        Authority.MayApprove.Contains(UnderwritingOverride);

    internal static AssigneeOption[] FetchAssignees(AccessSnapshot state, DemoApprovals demo, string? current)
    {
        // The replacement must be able to open, claim and decide on an internal case.
        string[] required = [AccessPolicy.ApplicationsManage, AccessPolicy.QuotesCalculate, "customers.fetch",
            "medical.fetch", AccessPolicy.UnderwritingManage];
        return state.Users.Where(user => user.Uid != current &&
                required.All(grant => AccessPolicy.AuthorizedActor(state, user.Uid, grant) != null) &&
                demo.Resolve(state, user.Uid) is { IsHuman: true, UnderwritingLimit: >= 0 } authority &&
                authority.MaySubmit.Contains(UnderwritingDecision))
            .Select(user => new AssigneeOption(user.Uid, DisplayName(state, user.Uid)))
            .OrderBy(option => option.DisplayName, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static string DisplayName(AccessSnapshot state, string? uid)
    {
        var name = state.Users.FirstOrDefault(u => u.Uid == uid)?.DisplayName;
        return string.IsNullOrWhiteSpace(name) || name.Contains('@') || Guid.TryParse(name, out _) ?
            "Staff member" : name;
    }

    internal bool MayApprove(string? maker)
    {
        if (string.IsNullOrWhiteSpace(maker) || !Manage || Authority is null || Exposure <= 0)
            return false;

        return new AuthorityPolicy().Review(new(UnderwritingOverride, maker, Exposure), Authority)
            == AuthorityOutcome.Permitted;
    }

    internal bool RequiresApproval(UnderwritingLife current, int next, bool ratedTermsExist)
    {
        // A referral is an open question. Replacing final terms or reversing a decline is an override.
        var previous = (AssessmentOutcome)current.Outcome;
        var changedTerms = (previous is AssessmentOutcome.Rated or AssessmentOutcome.Excluded && ratedTermsExist)
            || current.Outcome != next;
        return Authority?.UnderwritingLimit is not decimal limit || Exposure > limit ||
            changedTerms && previous is not (AssessmentOutcome.Referred or AssessmentOutcome.EvidenceRequired);
    }
}
