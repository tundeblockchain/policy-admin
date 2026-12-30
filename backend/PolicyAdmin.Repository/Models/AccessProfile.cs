namespace PolicyAdmin.Repository.Models;

public sealed record AccessProfile(string DisplayName, string[] Roles, string[] Permissions, string? BrokerageId)
{
    // Npgsql reports array columns as System.Array. Dapper binds the typed properties by name.
    private AccessProfile() : this(null!, [], [], null) { }
}
