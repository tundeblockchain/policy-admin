using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests.Customers;

public sealed class CustomerMergeTests
{
    private const string First = "CUS-000001", Second = "CUS-000002";
    private const string Email = "contact.email";
    private static readonly AccessActor Checker = new("staff", new AccessProfile("Staff", ["Staff"],
        ["customers.fetch", "customers.approve"], null));

    private static CustomerRecord Example(string reference, string? email) =>
        new(reference, new IndividualDetails(
            new PersonalDetails("Ms", "Jo", "Example", new DateOnly(1995, 1, 1), "British", "UK", "UK"),
            new EmploymentDetails(null, "Employed", null),
            new ContactDetails(email, null, null, null, null, null, null, null)), new("Simulated", "Simulated"), []);

    private static MergeState State()
    {
        var access = new AccessSnapshot(
            [new ManagedUser("staff", "staff@example.test", "Staff", ["Staff"], null, true, 1)],
            [new ManagedRole("Staff", Checker.Profile.Permissions, 1)]);
        var row = new MergeRow(4, First, Second, 2, 3, [Email], [Email], "admin", "admin@example.test", 4, "Pending");
        return new(access, [row], new() { [First] = new(First, 2, null, null), [Second] = new(Second, 3, null, null) },
            new() { [First] = Example(First, null), [Second] = Example(Second, "example@example.test") });
    }

    [Theory]
    [InlineData("stale", AccessOutcome.Conflict)]
    [InlineData("approved", AccessOutcome.Conflict)]
    [InlineData("revoked", AccessOutcome.Forbidden)]
    [InlineData("self", AccessOutcome.Forbidden)]
    [InlineData("same username", AccessOutcome.Forbidden)]
    [InlineData("scope changed", AccessOutcome.Conflict)]
    [InlineData("ok", AccessOutcome.Allowed)]
    public async Task ApprovalRechecksTheLockedState(string scenario, AccessOutcome expected)
    {
        var state = State();
        var row = state.Proposals.Single();
        switch (scenario)
        {
            case "stale":
                state.Customers[First] = state.Customers[First] with { Revision = 5 };
                break;
            case "approved":
                state.Proposals[0] = row with { Status = "Approved" };
                break;
            case "revoked":
                state.Access.Roles[0] = new ManagedRole("Staff", ["customers.fetch"], 2);
                break;
            case "self":
                state.Proposals[0] = row with { Maker = Checker.Subject };
                break;
            case "same username":
                state.Proposals[0] = row with { MakerName = "STAFF@example.test" };
                break;
            case "scope changed":
                state.Customers[Second] = state.Customers[Second] with { AssignedSubject = "different" };
                break;
        }
        var repository = new Mock<ICustomerMergeRepository>(MockBehavior.Strict);
        repository.Setup(r => r.SaveMergeChangesAsync(null, row.Id,
                It.IsAny<Func<MergeState, AccessResult<MergeCommand>>>(), CancellationToken.None))
            .Returns((string[]? references, long? id, Func<MergeState, AccessResult<MergeCommand>> validate,
                CancellationToken token) => Task.FromResult(validate(state).Outcome));
        var service = new CustomerMergeService(repository.Object);
        Assert.Equal(expected, await service.RecordMergeDecisionAsync(Checker, row.Id, new("4", null), true, default));
        repository.VerifyAll();
    }

    [Fact]
    public void EveryDifferenceNeedsExactlyOneExplicitSelection()
    {
        var comparison = MergePolicy.Compare(State(), First, Second).Data!;
        Assert.Equal(Email, Assert.Single(comparison.Fields));
        Assert.False(MergeFields.Valid(comparison.Fields, []));
        Assert.False(MergeFields.Valid(comparison.Fields, new() { [Email] = "automatic" }));
        Assert.False(MergeFields.Valid(comparison.Fields, new() { [Email] = "survivor", ["owner"] = "duplicate" }));
        Assert.True(MergeFields.Valid(comparison.Fields, new() { [Email] = "duplicate" }));
    }
}
