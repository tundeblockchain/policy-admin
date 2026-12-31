namespace PolicyAdmin.Repository.Models;

public sealed record ManagedUser(string Uid, string Username, string DisplayName, string[] Roles,
    string? BrokerageId, bool Active, long Revision)
{
    private ManagedUser() : this(null!, null!, null!, [], null, false, 0) { }
}

public sealed record ManagedRole(string Name, string[] Permissions, long Revision)
{
    private ManagedRole() : this(null!, [], 0) { }
}
public sealed record AccessSnapshot(ManagedUser[] Users, ManagedRole[] Roles)
{
    public AuthorityLimit[] Limits { get; init; } = [];
}

public abstract record AccessChange;
public sealed record RoleChange(string Name, string[] Permissions, long? Revision) : AccessChange;
public sealed record Assignment(string Uid, string[] Roles, bool? Active, long Revision) : AccessChange;

public enum AccessOutcome { Allowed, Forbidden, Invalid, Missing, Conflict, Unavailable }
public sealed record Decision(AccessOutcome Outcome, string? Actor = null);
