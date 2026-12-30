using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using Xunit;

namespace PolicyAdmin.Api.Tests.Administration;

public sealed class CustomerGrantTests
{
    private static AccessSnapshot Directory(string grant) => new(
        [
            new("admin", "admin@example.test", "Administrator", ["System Administrator"], null, true, 1),
            new("editor", "editor@example.test", "Editor", ["Editor", "General"], null, true, 2),
            new("staff", "staff@example.test", "Staff", ["General"], null, true, 3),
            new("reader", "reader@example.test", "Reader", ["Restricted"], null, true, 4)
        ],
        [
            new("System Administrator", ["roles.edit", "users.edit", "roles.fetch", "users.fetch"], 1),
            new("Editor", ["roles.edit", "users.edit"], 2),
            new("General", ["dashboard.view"], 3),
            new("Restricted", [grant], 4)
        ]);

    [Theory]
    [InlineData("customers.fetch")]
    [InlineData("customers.edit")]
    [InlineData("customers.approve")]
    [InlineData("brokerage.viewAll")]
    public void DelegatedEditorCannotGainSensitiveAccessThroughAnotherRoleOrAssignment(string grant)
    {
        var state = Directory(grant);
        AccessChange[] changes =
        [
            new RoleChange("General", [grant], 3),
            new RoleChange("New", [grant], null),
            new RoleChange("Restricted", [], 4),
            new Assignment("staff", ["General", "Restricted"], true, 3),
            new Assignment("reader", ["General"], true, 4),
            new Assignment("editor", ["Restricted"], true, 2)
        ];
        foreach (var change in changes)
        {
            Assert.Equal(AccessOutcome.Forbidden, AccessPolicy.Authorize(state, "editor", change).Outcome);
            Assert.Equal(AccessOutcome.Allowed, AccessPolicy.Authorize(state, "admin", change).Outcome);
        }
    }

    [Fact]
    public void DelegatedEditorCannotAddBothCustomerGrantsToOwnOrdinaryRole()
    {
        var state = Directory("customers.fetch");
        var escalate = new RoleChange("General", ["customers.fetch", "customers.edit"], 3);
        var ordinary = new RoleChange("General", ["dashboard.view", "internal.view"], 3);
        Assert.Equal(AccessOutcome.Forbidden, AccessPolicy.Authorize(state, "editor", escalate).Outcome);
        Assert.Equal(AccessOutcome.Allowed, AccessPolicy.Authorize(state, "editor", ordinary).Outcome);
    }
}
