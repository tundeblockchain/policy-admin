namespace PolicyAdmin.Repository.Models;

public sealed record AccessProfile(string DisplayName, string[] Roles, string[] Permissions, string? BrokerageId);
