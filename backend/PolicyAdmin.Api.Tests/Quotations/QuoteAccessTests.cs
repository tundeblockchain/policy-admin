using Moq;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Quotations;
using Xunit;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;
using static PolicyAdmin.Api.Tests.Quotations.QuoteFixture;

namespace PolicyAdmin.Api.Tests.Quotations;

public sealed class QuoteAccessTests
{
    private const string Brokerage = "test-brokerage";
    private static readonly QuoteRequest Joint = Full with { SecondLife = new(true, CustomerReference: Other) };

    [Fact]
    public async Task UseServerBirthDatesAndPreserveOriginalCustomerOrderAndAssignment()
    {
        var fixture = new QuoteFixture(Brokerage);
        var scope = new CustomerFilter(Brokerage, Maker);
        fixture.AllowCustomer(scope, Customer, 35);
        fixture.AllowCustomer(scope, Other, 40);
        fixture.ReturnRates(2m);
        var result = await fixture.Price(Joint with { FirstLife = Joint.SecondLife!, SecondLife = Joint.FirstLife });
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        Assert.Equal(Other, fixture.Saved!.FirstCustomerReference);
        Assert.Equal(Customer, fixture.Saved.SecondCustomerReference);
        Assert.Equal(Start.AddYears(-40), fixture.Saved.FirstBirthDate);
        Assert.Equal(Start.AddYears(-35), fixture.Saved.SecondBirthDate);
        Assert.Equal(Brokerage, fixture.Saved.BrokerageId);
        Assert.Equal(Maker, fixture.Saved.AssignedSubject);
    }

    [Fact]
    public async Task RejectWhenEitherLifeIsOutsideTheAssignedBrokerScope()
    {
        var fixture = new QuoteFixture(Brokerage);
        var scope = new CustomerFilter(Brokerage, Maker);
        fixture.AllowCustomer(scope, Customer, 35);
        fixture.Transaction.Setup(t => t.FetchCustomerAsync(scope, Other)).ReturnsAsync((CustomerRecord?)null);
        Assert.Equal(AccessOutcome.Missing, (await fixture.Price(Joint)).Outcome);
        Assert.Null(fixture.Saved);
    }

    [Fact]
    public async Task RecheckBrokerageVisibilityAndBreakdownAfterConcurrentRoleChange()
    {
        var fixture = new QuoteFixture(Brokerage, [Calculate, Breakdown, "customers.fetch", "brokerage.viewAll"]);
        var role = fixture.Snapshot.Access.Roles.Single();
        fixture.Snapshot.Access.Roles[0] = role with { Permissions = [Calculate, "customers.fetch"] };
        fixture.AllowCustomer(new(Brokerage, Maker), Customer, 35);
        fixture.ReturnRates(1m);
        var result = await fixture.Price(Full);
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        Assert.Null(result.Data!.Breakdown);
        Assert.Single(fixture.Lines);
    }

    [Fact]
    public async Task DenyRevokedAccessAndBrokerageReassignment()
    {
        var fixture = new QuoteFixture(Brokerage);
        var user = fixture.Snapshot.Access.Users.Single();
        fixture.Snapshot.Access.Users[0] = user with { BrokerageId = "elsewhere" };
        Assert.Equal(AccessOutcome.Forbidden, (await fixture.Price(Quick)).Outcome);
        fixture.Snapshot.Access.Users[0] = user with { Active = false };
        Assert.Equal(AccessOutcome.Forbidden, (await fixture.Price(Quick)).Outcome);
        fixture.Snapshot.Access.Users[0] = user;
        fixture.Snapshot.Access.Roles[0] = new("Broker", [Breakdown], 2);
        Assert.Equal(AccessOutcome.Forbidden, (await fixture.Price(Quick)).Outcome);
        fixture.Transaction.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PreventCalculationWithoutPermissionAndFullQuoteWithoutCustomerRead()
    {
        var denied = new QuoteFixture(grants: [Breakdown]);
        Assert.Equal(AccessOutcome.Forbidden, (await denied.Price(Quick)).Outcome);
        denied.Repository.VerifyNoOtherCalls();
        var unlinked = new QuoteFixture(Brokerage, [Calculate]);
        Assert.Equal(AccessOutcome.Forbidden, (await unlinked.Price(Full)).Outcome);
        unlinked.Repository.VerifyNoOtherCalls();
    }
}
