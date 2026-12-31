using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class ApprovalRepository(Lazy<NpgsqlDataSource> source) : IApprovalRepository
{
    public async Task<ApprovalState> ReadAsync(CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var state = await Snapshot(db, tx, null, token);
        await tx.CommitAsync(token);
        return state;
    }

    public async Task<AccessOutcome> ChangeAsync(Guid id, Func<ApprovalState, ApprovalDecision> decide,
        CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        // Share the administration lock so concurrent role revocations precede or follow the entire decision.
        await db.ExecuteAsync(new CommandDefinition("SELECT pg_advisory_xact_lock(24)",
            transaction: tx, cancellationToken: token));
        var decision = decide(await Snapshot(db, tx, id, token));
        if (decision.Outcome != AccessOutcome.Allowed)
            return decision.Outcome;

        var write = decision.Write ?? throw new InvalidOperationException("Missing approval write.");
        try
        {
            await db.ExecuteAsync(Save(write, tx, token));
            await tx.CommitAsync(token);
            return AccessOutcome.Allowed;
        }
        catch (PostgresException error) when (error.SqlState is "P0002" or "23505")
        {
            return AccessOutcome.Conflict;
        }
    }

    private static async Task<ApprovalState> Snapshot(NpgsqlConnection db, NpgsqlTransaction tx,
        Guid? id, CancellationToken token)
    {
        var access = await AccessRepository.Snapshot(db, tx, token);
        var parameters = new DynamicParameters();
        parameters.Add("approval_id", id, DbType.Guid);
        parameters.Add("approvals", direction: ParameterDirection.Output);
        await db.ExecuteAsync(new CommandDefinition("pas.\"Approval_f\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token));
        var rows = await db.QueryAsync<ApprovalRow>(new CommandDefinition("FETCH ALL FROM approval_rows",
            transaction: tx, cancellationToken: token));
        return new ApprovalState(access, rows.ToArray());
    }

    private static CommandDefinition Save(ApprovalWrite write, NpgsqlTransaction tx, CancellationToken token) =>
        new("pas.\"Approval_u\"", new
        {
            request_id = Guid.NewGuid().ToString("N"),
            approval_id = write.Id,
            expected = write.Revision,
            actor_uid = write.ActorUid,
            actor_name = write.ActorName,
            action_name = write.Transaction,
            details = write.Description,
            assessed_amount = write.Amount,
            new_status = write.Status,
            decision_reason = write.Reason,
            checker_uid = write.CheckerUid,
            checker_name = write.CheckerName
        }, tx, commandType: CommandType.StoredProcedure, cancellationToken: token);
}
