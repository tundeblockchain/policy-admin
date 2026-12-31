using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

// Parameter names match the PostgreSQL signatures. Npgsql generates the CALL statement.
internal static class Procedures
{
    public static CommandDefinition FetchProfile(string? uid, CancellationToken cancellation)
    {
        var parameters = new DynamicParameters();
        parameters.Add("uid", uid, DbType.String);
        parameters.Add("DisplayName", direction: ParameterDirection.Output);
        parameters.Add("Roles", direction: ParameterDirection.Output);
        parameters.Add("Permissions", direction: ParameterDirection.Output);
        parameters.Add("BrokerageId", direction: ParameterDirection.Output);

        return new CommandDefinition(
            "pas.\"Profile_f\"",
            parameters,
            commandType: CommandType.StoredProcedure,
            commandTimeout: 3,
            cancellationToken: cancellation);
    }

    public static CommandDefinition FetchAccess(NpgsqlTransaction transaction, CancellationToken cancellation)
    {
        var parameters = new DynamicParameters();
        parameters.Add("users", direction: ParameterDirection.Output);
        parameters.Add("roles", direction: ParameterDirection.Output);

        return new CommandDefinition(
            "pas.\"AccessRows_f\"",
            parameters,
            transaction,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellation);
    }

    public static CommandDefinition SaveRole(RoleChange role, string actor, NpgsqlTransaction transaction,
        CancellationToken cancellation) =>
        new("pas.\"Role_u\"",
            new
            {
                request_id = Guid.NewGuid().ToString("N"),
                actor,
                operation = role.Revision is null ? "insert" : "update",
                role_name = role.Name,
                expected = role.Revision,
                grants = role.Permissions
            },
            transaction,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellation);

    public static CommandDefinition AssignRoles(Assignment user, string actor, NpgsqlTransaction transaction,
        CancellationToken cancellation) =>
        new("pas.\"UserRoles_u\"",
            new
            {
                request_id = Guid.NewGuid().ToString("N"),
                actor,
                uid = user.Uid,
                expected = user.Revision,
                roles = user.Roles,
                enabled = user.Active
            },
            transaction,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellation);
}
