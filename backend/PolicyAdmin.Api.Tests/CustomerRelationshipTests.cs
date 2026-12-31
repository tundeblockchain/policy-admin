using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests.Customers;

public sealed class CustomerRelationshipTests
{
    private static readonly AccessActor Staff = new("staff", new("Sam", ["Staff"], ["customers.fetch"], null));
    private readonly Mock<ICustomerRepository> repository = new(MockBehavior.Strict);
    private CustomerService Service => new(repository.Object, new CustomerRegistrationService(), new());

    [Fact]
    public async Task EachJointHolderIsInsuredAndOnlyOnePays()
    {
        var first = new CustomerRelationship("CUS-A", "Alex Example", ["Life assured", "Policyholder"]);
        var second = new CustomerRelationship("CUS-B", "Sam Example", ["Life assured", "Policyholder", "Premium payer"]);
        var scope = new CustomerFilter(null, null);
        repository.Setup(r => r.FetchRelationshipsAsync(scope, first.Reference, CancellationToken.None))
            .ReturnsAsync([second]);
        repository.Setup(r => r.FetchRelationshipsAsync(scope, second.Reference, CancellationToken.None))
            .ReturnsAsync([first]);

        var fromFirst = await Service.FetchRelationshipsAsync(Staff, first.Reference, CancellationToken.None);
        var fromSecond = await Service.FetchRelationshipsAsync(Staff, second.Reference, CancellationToken.None);
        Assert.Equal(second, Assert.Single(fromFirst.Data!));
        Assert.Equal(first, Assert.Single(fromSecond.Data!));
        repository.VerifyAll();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BrokerScopePreservesAssignmentUnlessGrantedViewAll(bool viewAll)
    {
        var broker = new AccessActor("broker", new("Alex", ["Broker"],
            viewAll ? ["customers.fetch", "brokerage.viewAll"] : ["customers.fetch"], "brokerage-a"));
        var scope = new CustomerFilter("brokerage-a", viewAll ? null : broker.Subject);
        using var source = new CancellationTokenSource();
        repository.Setup(r => r.FetchRelationshipsAsync(scope, "visible", source.Token)).ReturnsAsync([]);
        repository.Setup(r => r.FetchRelationshipsAsync(scope, "hidden", source.Token))
            .ReturnsAsync((CustomerRelationship[]?)null);

        var visible = await Service.FetchRelationshipsAsync(broker, "visible", source.Token);
        Assert.Equal(AccessOutcome.Allowed, visible.Outcome);
        Assert.Empty(visible.Data!);
        var hidden = await Service.FetchRelationshipsAsync(broker, "hidden", source.Token);
        Assert.Equal(AccessOutcome.Missing, hidden.Outcome);
        Assert.Null(hidden.Data);
        repository.VerifyAll();
    }

    [Fact]
    public async Task MissingReadGrantAndInconsistentBrokerMappingNeverQueryRelationships()
    {
        var editOnly = Staff with { Profile = Staff.Profile with { Permissions = ["customers.edit"] } };
        var invalid = Staff with { Profile = Staff.Profile with { Roles = ["Broker"] } };
        foreach (var actor in new[] { editOnly, invalid })
        {
            var result = await Service.FetchRelationshipsAsync(actor, "CUS-A", CancellationToken.None);
            Assert.Equal(AccessOutcome.Forbidden, result.Outcome);
            Assert.Null(result.Data);
        }

        repository.VerifyNoOtherCalls();
    }
}
