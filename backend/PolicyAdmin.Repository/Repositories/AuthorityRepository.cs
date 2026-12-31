using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class AuthorityRepository(Lazy<NpgsqlDataSource> source) : IAuthorityRepository
{
    internal static async Task<AccessSnapshot> Snapshot(NpgsqlConnection db, NpgsqlTransaction tx,
        CancellationToken token)
    {
        var access = await AccessRepository.Snapshot(db, tx, token);
        var parameters = new DynamicParameters();
        parameters.Add("limits", direction: ParameterDirection.Output);
        await db.ExecuteAsync(new CommandDefinition("pas.\"AuthorityLimit_f\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token));
        var limits = await db.QueryAsync<AuthorityLimit>(new CommandDefinition("FETCH ALL FROM authority_limits",
            transaction: tx, cancellationToken: token));
        return access with { Limits = limits.ToArray() };
    }

    public async Task<AccessSnapshot> ReadAsync(CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var state = await Snapshot(db, tx, token);
        await tx.CommitAsync(token);
        return state;
    }

    public async Task<AccessOutcome> ChangeAsync(AuthorityLimit limit, Func<AccessSnapshot, LimitDecision> authorize,
        CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        await db.ExecuteAsync(new CommandDefinition(AccessRepository.LockAccess, transaction: tx, cancellationToken: token));
        var decision = authorize(await Snapshot(db, tx, token));
        if (decision.Outcome != AccessOutcome.Allowed)
            return decision.Outcome;

        try
        {
            await db.ExecuteAsync(new CommandDefinition("pas.\"AuthorityLimit_u\"", new
            {
                request_id = Guid.NewGuid().ToString("N"),
                actor_name = decision.Actor,
                target_uid = limit.Uid,
                expected_revision = limit.Revision,
                initial_underwriting = decision.PreviousUnderwriting,
                initial_claims = decision.PreviousClaims,
                underwriting_limit = limit.Underwriting,
                claims_limit = limit.Claims
            }, tx, commandType: CommandType.StoredProcedure, cancellationToken: token));
            await tx.CommitAsync(token);
            return AccessOutcome.Allowed;
        }
        catch (PostgresException error) when (error.SqlState is "P0002" or "23505")
        {
            return AccessOutcome.Conflict;
        }
    }
}
