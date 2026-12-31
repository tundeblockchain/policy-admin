using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;
using Xunit;
using static PolicyAdmin.Service.Policies.PersonalRelationshipPolicy;

namespace PolicyAdmin.Api.Tests.Customers;

public sealed class PersonalRelationshipTests
{
    private const string First = "CUS-A", Second = "CUS-B", Third = "CUS-C";
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 2, 1);
    private static readonly PersonalRelationshipRow Link =
        new(Guid.NewGuid(), First, Second, "Test Customer", "Parent", Start, End, 11);

    [Theory]
    [InlineData("Spouse", "Spouse")]
    [InlineData("Partner", "Partner")]
    [InlineData("Parent", "Child")]
    [InlineData("Child", "Parent")]
    [InlineData("Dependant", "DependsOn")]
    [InlineData("DependsOn", "Dependant")]
    public void BothViewsShareTheSameVersionAndEditsKeepOriginalOrientation(string label, string reciprocal)
    {
        var stored = Link with { Type = label };
        var first = ViewFrom(stored, First);
        var second = ViewFrom(stored, Second);
        Assert.Equal(first with { Type = reciprocal, RelatedReference = First }, second);
        var edit = new PersonalRelationshipInput(First, second.Type, Start, null, second.Revision);
        var plan = PlanChange("staff", Second, stored.Id, edit, new(Second, [stored]), First);
        Assert.Equal(new RelationshipWrite(stored.Id, "staff", First, Second, label, Start, null, stored.Revision),
            plan.Data);
    }

    [Fact]
    public void AdjacentPeriodsAreAllowedButAnOverlappingReciprocalPeriodIsRejected()
    {
        var snapshot = new RelationshipSnapshot(Second, [Link]);
        var input = new PersonalRelationshipInput(First, "Child", End, null);
        var overlap = input with { EffectiveFrom = End.AddDays(-1) };
        Assert.Equal(AccessOutcome.Allowed, PlanChange("staff", Second, null, input, snapshot, First).Outcome);
        Assert.Equal(AccessOutcome.Conflict, PlanChange("staff", Second, null, overlap, snapshot, First).Outcome);
    }

    [Fact]
    public void LinksCannotBeRetargetedOrWrittenUsingOldReferences()
    {
        var snapshot = new RelationshipSnapshot(First, [Link]);
        var edit = new PersonalRelationshipInput(Third, "Parent", Start, null, "11");
        Assert.Equal(AccessOutcome.Missing, PlanChange("staff", First, Link.Id, edit, snapshot, Third).Outcome);
        Assert.Equal(AccessOutcome.Conflict, PlanChange("staff", First, Link.Id, edit, snapshot, Second).Outcome);
        Assert.Equal(AccessOutcome.Missing, PlanChange("staff", First, Link.Id, edit, snapshot, null).Outcome);
    }

    [Fact]
    public void MergeCannotTurnAnExistingPersonalLinkIntoASelfLinkOrDuplicate()
    {
        var state = new MergeState(new([], []), [], [], []);
        state.PersonalLinks[First] = [Link];
        state.PersonalLinks[Second] = [Link];
        Assert.True(ConflictsWithMerge(state, First, Second));
        var other = Link with { Id = Guid.NewGuid(), Reference = Second, RelatedReference = Third, Type = "Child" };
        state.PersonalLinks[Third] = [other];
        Assert.True(ConflictsWithMerge(state, First, Third));
        state.PersonalLinks[Third] = [other with { EffectiveFrom = End, EffectiveUntilExclusive = null }];
        Assert.False(ConflictsWithMerge(state, First, Third));
    }

    [Theory]
    [InlineData("Staff", null, "customers.fetch")]
    [InlineData("Staff", null, "customers.edit")]
    [InlineData("Broker", "brokerage-a", "customers.fetch", "customers.edit")]
    public async Task EditingRequiresBothGrantsAndInternalScope(string role, string? brokerage, params string[] grants)
    {
        var repo = new Mock<IPersonalRelationshipRepository>(MockBehavior.Strict);
        var service = new PersonalRelationshipService(repo.Object);
        var actor = new AccessActor("member", new("Member", [role], grants, brokerage));
        var result = await service.SavePersonalRelationshipAsync(actor, First, null,
            new(Second, "Spouse", Start, null), default);
        Assert.Equal(AccessOutcome.Forbidden, result);
        repo.VerifyNoOtherCalls();
    }

    [Fact]
    public void ARevisionIsMandatoryOnlyWhenAmending()
    {
        var input = new PersonalRelationshipInput(Second, "Parent", Start, End);
        Assert.True(IsValid(First, null, input));
        Assert.False(IsValid(First, Link.Id, input));
        Assert.False(IsValid(First, null, input with { Revision = "11" }));
        Assert.True(IsValid(First, Link.Id, input with { Revision = "11" }));
    }
}
