using System.Data;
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
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellation);
        var snapshot = await Snapshot(connection, transaction, cancellation);
        await transaction.CommitAsync(cancellation);
        return snapshot;
    }

    internal static async Task<AccessSnapshot> Snapshot(NpgsqlConnection connection,
        NpgsqlTransaction transaction, CancellationToken cancellation)
    {
        var command = Procedures.FetchAccess(transaction, cancellation);
        var rows = await connection.FetchOutputsAsync(command);
        return new AccessSnapshot(rows.Get<ManagedUser[]>("users"), rows.Get<ManagedRole[]>("roles"));
    }

    public async Task<AccessOutcome> ChangeAsync(AccessChange change, Func<AccessSnapshot, Decision> authorize,
        CancellationToken cancellation)
    {
        await using var connection = await source.Value.OpenConnectionAsync(cancellation);
        await using var transaction = await connection.BeginTransactionAsync(cancellation);
        // Serialise changes before reading the latest actor grants and last administrator count.
        await connection.ExecuteAsync(TransactionLocks.Access(transaction, cancellation));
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
