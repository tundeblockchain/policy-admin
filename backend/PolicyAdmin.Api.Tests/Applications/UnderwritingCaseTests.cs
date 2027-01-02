using PolicyAdmin.Api.Tests.Quotations;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Underwriting;
using Xunit;
using static PolicyAdmin.Service.Applications.UnderwritingOperation;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed partial class UnderwritingCaseTests
{
    private static readonly Guid Submission = Guid.NewGuid();
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;
    private static readonly UnderwritingAccess Broker = new("broker", "Broker", false, true, null, 250_000m);
    private static readonly UnderwritingAccess Manager = new("manager", "Manager", true, false, null, 250_000m);
    private static readonly AccessSnapshot Snapshot = new([], []);
    private static readonly ApplicationLifeRow Life = new((int)LifePosition.First, [], true, true, Guid.NewGuid(),
        (int)AssessmentOutcome.Standard, (int)AssessmentDisposition.Recorded, []);

    private static async Task<StoredQuote> PriceQuoteAsync()
    {
        var fixture = new QuoteFixture();
        fixture.AllowCustomer(new(null, null), QuoteFixture.Customer, 35);
        fixture.ReturnRates(1m);
        await fixture.Price(QuoteFixture.Full);
        Assert.NotNull(fixture.Saved);
        return new(fixture.Saved, fixture.Covers, fixture.Lines, Now, null, null, null, []);
    }

    private static UnderwritingCase Project(StoredQuote quote, params UnderwritingActionRow[] actions) =>
        new([new(1, Submission, [Life], "Tester", Now)], actions, quote,
            MidpointRounding.AwayFromZero, Now, new ApplicationSettings().OfferValidityDays);

    [Fact]
    public async Task ReassignmentDoesNotExposeApprovalOfOwnProposalOnAnotherLife()
    {
        var quote = await PriceQuoteAsync();
        var reviewer = Manager with
        {
            Authority = new(Manager.Uid, true, new HashSet<ApprovalTransaction>(),
                new HashSet<ApprovalTransaction> { ApprovalTransaction.UnderwritingOverride }, 500_000m, null)
        };
        var second = Life with { Life = (int)LifePosition.Second };
        var proposal = new UnderwritingActionRow(1, Submission, (int)PendingDecision, Life.Life,
            null, null, null, (int)AssessmentOutcome.Standard, "Synthetic", null, null, "Staff", Now, [], Manager.Uid);
        var work = new UnderwritingCase([new(1, Submission, [Life, second], "Tester", Now)],
            [proposal, proposal with { Revision = 2, Life = second.Life, ActorUid = "other" }],
            quote with { Quote = quote.Quote with { SecondCustomerReference = QuoteFixture.Other } },
            MidpointRounding.AwayFromZero, Now, new ApplicationSettings().OfferValidityDays);
        var summary = work.Describe(reviewer, Snapshot, 1, Now, true);
        Assert.True(summary.CanApprove);
        Assert.Collection(summary.Lives, first => Assert.False(first.CanApprove), other => Assert.True(other.CanApprove));
    }

    [Fact]
    public async Task AClaimRequiresDecisionAuthority()
    {
        var quote = await PriceQuoteAsync();
        var work = Project(quote);
        var summary = work.Describe(Manager, Snapshot, 1, Now, true);
        Assert.False(summary.CanClaim);
        Assert.Equal(AccessOutcome.Forbidden,
            UnderwritingCommands.Prepare(Claim, new(0, 1), work, summary, Manager, quote, Now).Outcome);
        Assert.Null(work.Describe(Broker, Snapshot, 1, Now, true).AnnualGbp);
    }

    [Fact]
    public async Task RestrictedOfferRequiresExplicitConsentAndStopsAtExpiry()
    {
        var quote = await PriceQuoteAsync();
        var expiry = Now.AddDays(1);
        var presentation = new UnderwritingActionRow(1, Submission, (int)Offer, null, null, null,
            null, null, null, quote.Quote.AnnualGbp, expiry, "Staff", Now, [], Manager.Uid);
        var work = Project(quote, presentation);
        var summary = work.Describe(Broker, Snapshot, 1, expiry.AddTicks(-1), true);
        Assert.True(summary.CanAccept);
        Assert.Empty(summary.Lives);
        Assert.Empty(summary.History);
        Assert.Empty(summary.Evidence);
        Assert.Null(summary.Decision);
        Assert.False(work.Describe(Broker, Snapshot, 1, expiry, true).CanAccept);
        Assert.False(work.Describe(Broker, Snapshot, 1, Now, false).CanAccept);

        AccessOutcome AcceptOffer(UnderwritingRequest request) =>
            UnderwritingCommands.Prepare(Accept, request, work, summary, Broker, quote, Now).Outcome;
        Assert.Equal(AccessOutcome.Invalid, AcceptOffer(new(1, 1)));
        Assert.Equal(AccessOutcome.Conflict, AcceptOffer(new(0, 1, Consent: true)));
        Assert.Equal(AccessOutcome.Conflict, AcceptOffer(new(1, 0, Consent: true)));
        Assert.Equal(AccessOutcome.Allowed, AcceptOffer(new(1, 1, Consent: true)));
    }
}
