namespace PolicyAdmin.Repository.Models;

public sealed record AccessActor(string Subject, AccessProfile Profile);
public sealed record RoleCatalog(ManagedRole[] Roles, string[] Permissions);
public sealed record AccessResult<T>(AccessOutcome Outcome, T? Data = null) where T : class;
