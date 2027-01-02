using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Policies;
using Xunit;
using static PolicyAdmin.Service.Applications.UnderwritingOperation;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed partial class UnderwritingCaseTests
{
    private static UnderwritingAccess Owner => Manager with
    {
        Authority = new AuthorityActor(Manager.Uid, true,
            new HashSet<ApprovalTransaction> { ApprovalTransaction.UnderwritingDecision },
            new HashSet<ApprovalTransaction> { ApprovalTransaction.UnderwritingOverride },
            Manager.Exposure, null)
    };

    private static UnderwritingActionRow ClaimAction => new(1, Submission, (int)Claim, null, null,
        null, null, null, null, null, null, Owner.Username, Now.AddDays(-2), [], Owner.Uid);

    [Fact]
    public async Task RenewOnlyExpiredUnchangedTermsAndRequireNewConsent()
    {
        var quote = await PriceQuoteAsync();
        var presented = ClaimAction with
        {
            Revision = 2, Kind = (int)Offer, AnnualGbp = quote.Quote.AnnualGbp,
            ExpiresAt = Now, DateModified = Now.AddDays(-1)
        };
        var work = Project(quote, presented, ClaimAction);
        UnderwritingSummary Summary(DateTimeOffset at, bool active = true) =>
            work.Describe(Owner, Snapshot, 1, at, active);
        Assert.False(Summary(Now.AddTicks(-1)).CanRenew);
        Assert.False(Summary(Now, false).CanRenew);
        Assert.False(work.Describe(Broker, Snapshot, 1, Now, true).CanRenew);
        Assert.True(Summary(Now).CanRenew);

        var command = new UnderwritingRequest(2, 1, Reason: "Re-present unchanged terms");
        var result = UnderwritingCommands.Prepare(Renew, command, work, Summary(Now), Owner, quote, Now);
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        var renewed = Assert.IsType<UnderwritingActionRow>(result.Data) with { Revision = 3 };
        Assert.Equal(presented.AnnualGbp, renewed.AnnualGbp);
        Assert.Equal(presented.Revision, renewed.RelatedRevision);
        Assert.Equal(Now.AddDays(new ApplicationSettings().OfferValidityDays), renewed.ExpiresAt);

        var updated = Project(quote, ClaimAction, renewed, presented);
        var next = updated.Describe(Owner, Snapshot, 1, Now, true);
        Assert.False(next.Accepted);
        Assert.False(next.CanRenew);
        Assert.Equal(AccessOutcome.Conflict,
            UnderwritingCommands.Prepare(Renew, command with { Revision = 3 }, updated, next, Owner, quote, Now).Outcome);

        var view = updated.Describe(Broker, Snapshot, 1, Now, true);
        AccessResult<UnderwritingActionRow> Confirm(int revision, bool consent) =>
            UnderwritingCommands.Prepare(Accept, new(revision, 1, Consent: consent), updated, view, Broker, quote, Now);
        Assert.Equal(AccessOutcome.Conflict, Confirm(2, true).Outcome);
        Assert.Equal(AccessOutcome.Invalid, Confirm(3, false).Outcome);
        Assert.Equal(renewed.Revision, Confirm(3, true).Data!.RelatedRevision);

        var changed = Project(quote, ClaimAction, presented with { AnnualGbp = presented.AnnualGbp + 1m });
        Assert.False(changed.Describe(Owner, Snapshot, 1, Now, true).CanRenew);
    }

    [Fact]
    public async Task SeniorReviewerCanRecoverClaimAndOnlySelectAnEligibleReplacement()
    {
        var quote = await PriceQuoteAsync();
        var claim = ClaimAction with { ActorUid = "former" };
        var work = Project(quote, claim);
        var grants = new[] { AccessPolicy.ApplicationsManage, AccessPolicy.UnderwritingManage,
            AccessPolicy.QuotesCalculate, "customers.fetch", "medical.fetch", DemoApprovals.Fetch, DemoApprovals.Submit };
        var user = new ManagedUser(Owner.Uid, Owner.Username, "Staff", ["Team"], null, true, 1);
        var snapshot = new AccessSnapshot([user, user with { Uid = "disabled", Active = false }], [new("Team", grants, 1)]);
        var approvals = new DemoApprovals();
        approvals.People.Add(Owner.Uid, new(Owner.Exposure, null));
        approvals.People.Add("disabled", new(Owner.Exposure, null));
        var summary = work.Describe(Owner, snapshot, 1, Now, true, approvals);
        Assert.Equal(Owner.Uid, Assert.Single(summary.Assignees).Uid);
        Assert.False(work.Describe(Manager, snapshot, 1, Now, true, approvals).CanReassign);
        Assert.Empty(work.Describe(Broker, snapshot, 1, Now, true, approvals).Assignees);
        AccessResult<UnderwritingActionRow> Assign(string target, string reason) =>
            UnderwritingCommands.Prepare(Reassign, new(1, 1, AssigneeUid: target, Reason: reason),
                work, summary, Owner, quote, Now);
        Assert.Equal(AccessOutcome.Invalid, Assign("disabled", "Cover").Outcome);
        Assert.Equal(AccessOutcome.Invalid, Assign(Owner.Uid, "").Outcome);
        var change = Assert.IsType<UnderwritingActionRow>(Assign(Owner.Uid, "Recover former assignment").Data);
        var assigned = Project(quote, claim, change with { Revision = 2 });
        Assert.True(assigned.Describe(Owner, snapshot, 1, Now, true, approvals).CanWork);
    }
}
