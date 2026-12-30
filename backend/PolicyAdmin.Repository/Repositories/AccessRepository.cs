using System.Text.Json;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class AccessRepository(Lazy<NpgsqlDataSource> source) : IAccessRepository
{
    public async Task<AccessSnapshot> ReadAsync(CancellationToken cancellation)
    {
        await using var connection = await source.Value.OpenConnectionAsync(cancellation);
        return await Snapshot(connection, null, cancellation);
    }

    private static async Task<AccessSnapshot> Snapshot(NpgsqlConnection connection,
        NpgsqlTransaction? transaction, CancellationToken cancellation)
    {
        var json = await connection.QuerySingleAsync<string>(new CommandDefinition(
            """CALL pas."Access_f"(NULL)""", transaction: transaction, cancellationToken: cancellation));
        return JsonSerializer.Deserialize<AccessSnapshot>(json, JsonSerializerOptions.Web)
            ?? throw new JsonException("Missing access snapshot.");
    }

    public async Task<AccessOutcome> ChangeAsync(AccessChange change, Func<AccessSnapshot, Decision> authorize,
        CancellationToken cancellation)
    {
        await using var connection = await source.Value.OpenConnectionAsync(cancellation);
        await using var transaction = await connection.BeginTransactionAsync(cancellation);
        // Serialise changes before reading the latest actor grants and last administrator count.
        await connection.ExecuteAsync(new CommandDefinition("SELECT pg_advisory_xact_lock(24)",
            transaction: transaction, cancellationToken: cancellation));
        var current = await Snapshot(connection, transaction, cancellation);
        var decision = authorize(current);
        if (decision.Outcome != AccessOutcome.Allowed)
            return decision.Outcome;

        var actor = decision.Actor ?? throw new InvalidOperationException("Missing authenticated actor");
        var request = Guid.NewGuid().ToString("N");
        var command = change switch
        {
            RoleChange role => new CommandDefinition(
                """CALL pas."Role_u"(@request,@actor,@intent,@Name,@Revision,@Permissions)""",
                new { request, actor, intent = role.Revision is null ? "insert" : "update",
                    role.Name, role.Revision, role.Permissions }, transaction, cancellationToken: cancellation),
            Assignment user => new CommandDefinition(
                """CALL pas."UserRoles_u"(@request,@actor,@Uid,@Revision,@Roles,@Active)""",
                new { request, actor, user.Uid, user.Revision, user.Roles, user.Active },
                transaction, cancellationToken: cancellation),
            _ => throw new ArgumentOutOfRangeException(nameof(change))
        };
        try
        {
            await connection.ExecuteAsync(command);
            await transaction.CommitAsync(cancellation);
            return AccessOutcome.Allowed;
        }
        catch (PostgresException error) when (error.SqlState is "23505" or "23514" or "23503" or "P0002" ||
            (error.SqlState == "P0001" && error.MessageText == "Stale revision"))
        {
            return error.SqlState switch
            {
                "23514" or "23503" => AccessOutcome.Invalid,
                "P0002" => AccessOutcome.Missing,
                _ => AccessOutcome.Conflict
            };
        }
    }
}
