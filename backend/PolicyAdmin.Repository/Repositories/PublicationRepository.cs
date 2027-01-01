using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class PublicationRepository(Lazy<NpgsqlDataSource> source) : IPublicationRepository
{
    public async Task<PublicationState> FetchPublicationStateAsync(CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var state = await FetchSnapshotAsync(db, tx, token);
        await tx.CommitAsync(token);
        return state;
    }

    public async Task<AccessOutcome> ChangePublicationAsync(Func<PublicationState, PublicationDecision> decide,
        CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
        // Exclusive against other decisions, grant changes and draft inserts. Read after acquiring the lock
        // to see any transaction that committed while this one waited.
        await db.ExecuteAsync(TransactionLocks.Access(tx, token));
        var decision = decide(await FetchSnapshotAsync(db, tx, token));
        if (decision.Outcome != AccessOutcome.Allowed)
            return decision.Outcome;

        try
        {
            if (decision.Write is { } write)
                await db.ExecuteAsync(BuildPublicationCommand(write, decision.Predecessors ?? [], tx, token));
            else if (decision.FormulaWrite is { } formula)
                await db.ExecuteAsync(FormulaPublicationCommands.BuildWriteCommand(formula, tx, token));
            else
                throw new InvalidOperationException("Missing publication write.");

            // A formula cannot outlive the product it prices. Both closures must commit with the successor.
            if (decision.FormulaClosure is { } closure)
                await db.ExecuteAsync(FormulaPublicationCommands.BuildWriteCommand(closure, tx, token));
            await tx.CommitAsync(token);
            return AccessOutcome.Allowed;
        }
        catch (PostgresException error) when (error.SqlState is PostgresErrorCodes.SerializationFailure
            or PostgresErrorCodes.UniqueViolation)
        {
            return AccessOutcome.Conflict;
        }
    }

    internal static async Task<PublicationState> FetchSnapshotAsync(NpgsqlConnection db, NpgsqlTransaction tx,
        CancellationToken token)
    {
        var access = await AuthorityRepository.Snapshot(db, tx, token);
        var products = await ProductVersionRepository.FetchVersionsAsync(db, tx, token);
        var rates = await RateRepository.FetchRateVersionsAsync(db, tx, token);
        var parameters = new DynamicParameters();
        parameters.Add("Rows", direction: ParameterDirection.Output);
        parameters.Add("RateVersionIds", direction: ParameterDirection.Output);
        parameters.Add("Creators", direction: ParameterDirection.Output);
        var result = await db.FetchOutputsAsync(new CommandDefinition("pas.\"Publication_f\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token));
        var ids = result.Get<Guid[]>("RateVersionIds");
        var creators = result.Get<string[]>("Creators");
        if (ids.Length != creators.Length || ids.Length != rates.Length)
            throw new DataException("Inconsistent rate creator snapshot.");

        var byId = new Dictionary<Guid, string>();
        for (var i = 0; i < ids.Length; i++)
            if (string.IsNullOrWhiteSpace(creators[i]) || !byId.TryAdd(ids[i], creators[i]))
                throw new DataException("Invalid rate creator snapshot.");

        for (var i = 0; i < rates.Length; i++)
        {
            if (!byId.TryGetValue(rates[i].RateVersionId, out var creator))
                throw new DataException("Missing rate creator.");
            rates[i] = rates[i] with { CreatedBy = creator };
        }
        var snapshot = new PublicationState(access, result.Get<PublicationRow[]>("Rows"), products, rates);
        return await FormulaPublicationCommands.FetchFormulaStateAsync(db, tx, snapshot, token);
    }

    private static CommandDefinition BuildPublicationCommand(PublicationWrite write, PublicationClosure[] previous,
        NpgsqlTransaction tx, CancellationToken token)
    {
        var parameters = new DynamicParameters();
        parameters.Add("Id", write.Id);
        parameters.Add("ProductVersionId", write.ProductVersionId);
        parameters.Add("RateVersionId", write.RateVersionId, DbType.Guid);
        parameters.Add("Status", write.Status);
        parameters.Add("Revision", write.Revision, DbType.Int64);
        parameters.Add("ActorUid", write.ActorUid);
        parameters.Add("ActorName", write.ActorName);
        parameters.Add("Reason", write.Reason, DbType.String);
        parameters.Add("Checker", write.Checker, DbType.String);
        parameters.Add("CheckerUid", write.CheckerUid, DbType.String);
        parameters.Add("EffectiveTo", write.EffectiveTo?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("PreviousIds", previous.Select(row => row.Id).ToArray());
        parameters.Add("PreviousRevisions", previous.Select(row => row.Revision).ToArray());
        parameters.Add("PreviousEnds", previous.Select(row => row.EffectiveTo).ToArray());
        return new("pas.\"Publication_u\"", parameters, tx, commandType: CommandType.StoredProcedure,
            cancellationToken: token);
    }
}
