using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class AccessRepository(Lazy<NpgsqlDataSource> source) : IAccessRepository
{
    // Shared by role, authority and approval writes.
    internal const string LockAccess = "SELECT pg_advisory_xact_lock(24)";

    public async Task<AccessSnapshot> ReadAsync(CancellationToken cancellation)
    {
        await using var connection = await source.Value.OpenConnectionAsync(cancellation);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellation);
        var snapshot = await Snapshot(connection, transaction, cancellation);
        await transaction.CommitAsync(cancellation);
        return snapshot;
    }

    internal static async Task<AccessSnapshot> Snapshot(NpgsqlConnection connection,
        NpgsqlTransaction transaction, CancellationToken cancellation)
    {
        await connection.ExecuteAsync(Procedures.FetchAccess(transaction, cancellation));

        // Cursor names are fixed by Access_f. The transaction owns both cursors.
        const string rows = "FETCH ALL FROM access_users; FETCH ALL FROM access_roles;";
        using var results = await connection.QueryMultipleAsync(
            new CommandDefinition(rows, transaction: transaction, cancellationToken: cancellation));
        var users = await results.ReadAsync<ManagedUser>();
        var roles = await results.ReadAsync<ManagedRole>();
        return new AccessSnapshot(users.ToArray(), roles.ToArray());
    }

    public async Task<AccessOutcome> ChangeAsync(AccessChange change, Func<AccessSnapshot, Decision> authorize,
        CancellationToken cancellation)
    {
        await using var connection = await source.Value.OpenConnectionAsync(cancellation);
        await using var transaction = await connection.BeginTransactionAsync(cancellation);
        // Serialise changes before reading the latest actor grants and last administrator count.
        await connection.ExecuteAsync(new CommandDefinition(LockAccess,
            transaction: transaction, cancellationToken: cancellation));
        var current = await Snapshot(connection, transaction, cancellation);
        var decision = authorize(current);
        if (decision.Outcome != AccessOutcome.Allowed)
            return decision.Outcome;

        var actor = decision.Actor ?? throw new InvalidOperationException("Missing authenticated actor");
        var command = change switch
        {
            RoleChange role => Procedures.SaveRole(role, actor, transaction, cancellation),
            Assignment user => Procedures.AssignRoles(user, actor, transaction, cancellation),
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
