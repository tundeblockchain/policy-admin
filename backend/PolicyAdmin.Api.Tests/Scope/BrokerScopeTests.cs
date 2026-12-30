using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using Xunit;

namespace PolicyAdmin.Api.Tests.Scope;

public class BrokerScopeTests
{
    private static readonly RecordAssignment Assigned = new("a", "uid-a");
    private static readonly RecordAssignment Elsewhere = new("b", "uid-a");

    private static BrokerScope Granted(params string[] permissions) =>
        Assert.IsType<BrokerScope>(BrokerScope.Resolve("uid-a", new("Alex", ["Broker"], permissions, "a")));

    [Fact]
    public void MissingIdentityOrBrokerageCannotResolveBrokerScope()
    {
        var profile = new AccessProfile("Alex", ["Broker"], ["customers.fetch"], "a");
        Assert.Null(BrokerScope.Resolve(null, profile));
        Assert.Null(BrokerScope.Resolve("uid-a", null));
        Assert.Null(BrokerScope.Resolve("uid-a", profile with { BrokerageId = " " }));
        Assert.Null(BrokerScope.Resolve("uid-a", profile with { BrokerageId = null, Roles = ["Staff"] }));
        Assert.Null(BrokerScope.Resolve("uid-a", profile with { Roles = [] }));
    }

    [Fact]
    public void WiderScopeAloneGrantsNoAction()
    {
        var scope = Granted("brokerage.viewAll");
        Assert.False(scope.CanFetch(Assigned));
        Assert.False(scope.CanEdit(Assigned));
        Assert.False(scope.CanReadMedical(Assigned));
        Assert.False(scope.CanIssue(Assigned, true, true));
    }

    [Fact]
    public void MedicalAccessRequiresBothGrantsAndAssignment()
    {
        Assert.False(Granted("customers.fetch").CanReadMedical(Assigned));
        Assert.False(Granted("medical.fetch").CanReadMedical(Assigned));
        var scope = Granted("customers.fetch", "medical.fetch");
        Assert.True(scope.CanReadMedical(Assigned));
        Assert.False(scope.CanReadMedical(new("a", null)));
        Assert.False(scope.CanReadMedical(new("a", "uid-b")));
    }

    [Fact]
    public void WideAccessNeverCrossesBrokeragesEvenForTheSameAssignee()
    {
        var scope = Granted("brokerage.viewAll", "customers.fetch", "customers.edit", "medical.fetch", "policies.issue");
        Assert.False(scope.CanFetch(Elsewhere));
        Assert.False(scope.CanEdit(Elsewhere));
        Assert.False(scope.CanReadMedical(Elsewhere));
        Assert.False(scope.CanIssue(Elsewhere, true, true));
    }

    [Fact]
    public void ReadOnlyRestrictionSurvivesOverlappingGrants()
    {
        var profile = new AccessProfile("Alex", ["Broker", " broker read-only "],
            ["customers.fetch", "customers.edit", "policies.issue"], "a");
        var scope = Assert.IsType<BrokerScope>(BrokerScope.Resolve("uid-a", profile));
        Assert.True(scope.CanFetch(Assigned));
        Assert.False(scope.CanEdit(Assigned));
        Assert.False(scope.CanIssue(Assigned, true, true));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void IssuanceRequiresCompletedAndPermittingUnderwriting(bool complete, bool permitted, bool allowed)
    {
        var scope = Granted("policies.issue");
        Assert.Equal(allowed, scope.CanIssue(Assigned, complete, permitted));
        Assert.False(scope.CanIssue(new("a", "uid-b"), complete, permitted));
    }

    [Fact]
    public void EditingRequiresAssignmentAndEditGrant()
    {
        Assert.False(Granted("customers.fetch").CanEdit(Assigned));
        var scope = Granted("customers.edit");
        Assert.True(scope.CanEdit(Assigned));
        Assert.False(scope.CanEdit(new("a", "uid-b")));
        Assert.False(scope.CanFetch(Assigned));
    }
}
