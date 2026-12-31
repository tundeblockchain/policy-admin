using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests.Customers;

public sealed class CustomerMatchTests
{
    private static readonly CustomerMatch Request = new("Alex  Sam", "Example", new DateOnly(1995, 6, 1),
        "ZZ1 1ZZ", new DateOnly(2026, 1, 1));
    private static readonly AccessActor Broker = new("broker",
        new AccessProfile("Broker", ["Broker"], ["customers.fetch"], "own"));

    [Theory]
    [InlineData(true, false, false, 2)]
    [InlineData(false, true, true, 2)]
    [InlineData(true, true, true, 1)]
    public async Task UsesConfiguredCriteriaOnlyInsideBrokerScope(bool name, bool birth, bool postcode, int expected)
    {
        var rules = new CustomerMatching { Name = name, DateOfBirth = birth, Postcode = postcode };
        var filter = new MatchFilter(new("own", "broker"), birth ? Request.DateOfBirth : null,
            Request.EffectiveFrom, AddressUse.Residential);
        var repository = new Mock<ICustomerRepository>(MockBehavior.Strict);
        repository.Setup(r => r.FetchMatchCandidatesAsync(filter, CancellationToken.None)).ReturnsAsync([
            new MatchCandidate("CUS-000001", "Alex Sam", "EXAMPLE", "zz11zz"),
            new MatchCandidate("CUS-000002", "Other", "Example", "ZZ1 1ZZ"),
            new MatchCandidate("CUS-000003", "Alex Sam", "Example", null)
        ]);
        var service = new CustomerService(repository.Object, new CustomerRegistrationService(), rules);
        var result = await service.FindMatchingCustomersAsync(Broker, Request, CancellationToken.None);
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        Assert.Equal(expected, result.Data!.Length);
        Assert.Equal("CUS-000001", result.Data.First().Reference);
        repository.VerifyAll();
    }

    [Fact]
    public async Task InvalidRequestAndMissingScopeNeverReachPersistence()
    {
        var repository = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var service = new CustomerService(repository.Object, new CustomerRegistrationService(), new());
        var denied = Broker with { Profile = Broker.Profile with { BrokerageId = null } };
        var invalid = Request with { Postcode = " " };
        Assert.Equal(AccessOutcome.Forbidden, (await service.FindMatchingCustomersAsync(denied, Request, default)).Outcome);
        Assert.Equal(AccessOutcome.Invalid, (await service.FindMatchingCustomersAsync(Broker, invalid, default)).Outcome);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public void RefusesMatchAllConfiguration()
    {
        var rules = new CustomerMatching { Name = false, DateOfBirth = false, Postcode = false };
        Assert.Throws<InvalidOperationException>(rules.Validate);
    }
}
