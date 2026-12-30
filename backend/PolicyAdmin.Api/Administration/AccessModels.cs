namespace PolicyAdmin.Api.Administration;

public sealed record ManagedUser(string Uid, string Username, string DisplayName, string[] Roles,
    string? BrokerageId, bool Active, long Revision);

public sealed record ManagedRole(string Name, string[] Permissions, long Revision);
public sealed record AccessSnapshot(ManagedUser[] Users, ManagedRole[] Roles);

public abstract record AccessChange;
public sealed record RoleChange(string Name, string[] Permissions, long? Revision) : AccessChange;
public sealed record Assignment(string Uid, string[] Roles, bool? Active, long Revision) : AccessChange;

public enum AccessOutcome { Allowed, Forbidden, Invalid, Missing, Conflict }
public sealed record Decision(AccessOutcome Outcome, string? Actor = null);

public interface IAccessRepository
{
    Task<AccessSnapshot> ReadAsync(CancellationToken cancellation);
    Task<AccessOutcome> ChangeAsync(AccessChange change, Func<AccessSnapshot, Decision> authorize,
        CancellationToken cancellation);
}
