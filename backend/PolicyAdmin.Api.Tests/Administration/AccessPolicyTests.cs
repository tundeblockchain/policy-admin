using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using Xunit;

namespace PolicyAdmin.Api.Tests.Administration;

public class AccessPolicyTests
{
    private const string Admin = "System Administrator";
    private static readonly ManagedUser Actor = new("admin", "admin@example.test", "Admin", [Admin], null, true, 11);
    private static readonly ManagedUser Staff = new("staff", "staff@example.test", "Sam", ["Staff"], null, true, 9);
    private static readonly ManagedUser Broker = new("broker", "broker@example.test", "Alex", ["Broker"], "A", true, 13);
    private static readonly ManagedRole[] Roles =
    [
        new(Admin, ["roles.fetch", "users.fetch", "roles.edit", "users.edit"], 1),
        new("Staff", ["dashboard.view"], 2),
        new("Broker", ["customers.fetch"], 3),
        new("Editor", ["roles.edit", "users.edit"], 4)
    ];

    private static Decision Decide(AccessChange change, ManagedUser? actor = null, ManagedUser? staff = null) =>
        AccessPolicy.Authorize(new([actor ?? Actor, staff ?? Staff, Broker], Roles), Actor.Uid, change);

    [Fact]
    public void AssignMultipleRolesUsingVerifiedUsername()
    {
        var decision = Decide(new Assignment("staff", ["Staff", "Editor"], true, 9));
        Assert.Equal(AccessOutcome.Allowed, decision.Outcome);
        Assert.Equal("admin@example.test", decision.Actor);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CannotRemoveOrDeactivateFinalAdministrator(bool active)
    {
        var assignment = new Assignment("admin", active ? ["Staff"] : [Admin], active, 11);
        Assert.Equal(AccessOutcome.Conflict, Decide(assignment).Outcome);
        var other = Staff with { Roles = [Admin] };
        Assert.Equal(AccessOutcome.Conflict, Decide(assignment, staff: other with { Active = false }).Outcome);
        Assert.Equal(AccessOutcome.Conflict, Decide(assignment, staff: other with { Username = "" }).Outcome);
        Assert.Equal(AccessOutcome.Allowed, Decide(assignment, staff: other).Outcome);
    }

    [Fact]
    public void CannotStripEssentialPermissionsFromAdministratorTemplate()
    {
        var change = new RoleChange(Admin, ["roles.fetch"], 1);
        Assert.Equal(AccessOutcome.Conflict, Decide(change).Outcome);
    }

    [Fact]
    public void RechecksAccessAfterConcurrentChange()
    {
        var role = new RoleChange("Custom", ["customers.fetch", "customers.approve"], null);
        Assert.Equal(AccessOutcome.Allowed, Decide(role).Outcome);
        Assert.Equal(AccessOutcome.Forbidden, Decide(role, Actor with { Active = false }).Outcome);
        Assert.Equal(AccessOutcome.Forbidden, Decide(role, Actor with { Roles = ["Staff"] }).Outcome);
        Assert.Equal(AccessOutcome.Forbidden, Decide(role, Actor with { BrokerageId = "A" }).Outcome);
    }

    [Fact]
    public void DelegatedEditorCannotGrantOrRemoveAdministration()
    {
        var editor = Actor with { Roles = ["Editor"] };
        Assert.Equal(AccessOutcome.Forbidden,
            Decide(new RoleChange("Escalate", ["roles.edit"], null), editor).Outcome);
        Assert.Equal(AccessOutcome.Forbidden,
            Decide(new Assignment("staff", [Admin], true, 9), editor).Outcome);
        Assert.Equal(AccessOutcome.Forbidden,
            Decide(new Assignment("admin", ["Staff"], true, 11), editor).Outcome);
    }

    [Fact]
    public void RejectsMixedOrMismatchedScopes()
    {
        Assert.Equal(AccessOutcome.Invalid, Decide(new Assignment("broker", ["Staff", "Broker"], true, 13)).Outcome);
        Assert.Equal(AccessOutcome.Invalid, Decide(new Assignment("staff", ["Broker"], true, 9)).Outcome);
        Assert.Equal(AccessOutcome.Invalid, Decide(new RoleChange("Broker", ["users.edit"], 3)).Outcome);
    }

    [Fact]
    public void DeniesDuplicateUnknownOrStaleValues()
    {
        Assert.Equal(AccessOutcome.Conflict, Decide(new RoleChange("staff", [], null)).Outcome);
        Assert.Equal(AccessOutcome.Invalid, Decide(new RoleChange("Example", ["unknown"], null)).Outcome);
        Assert.Equal(AccessOutcome.Invalid, Decide(new Assignment("staff", ["missing"], true, 9)).Outcome);
        Assert.Equal(AccessOutcome.Conflict, Decide(new Assignment("staff", ["Staff"], true, 8)).Outcome);
        Assert.Equal(AccessOutcome.Conflict, Decide(new RoleChange("Staff", [], 1)).Outcome);
    }
}
