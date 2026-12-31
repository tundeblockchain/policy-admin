using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class CustomerMergeRepository(Lazy<NpgsqlDataSource> source) : ICustomerMergeRepository
{
    public async Task<MergeState> FetchMergeStateAsync(string[]? references, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var state = await FetchMergeSnapshotAsync(db, tx, references, null, token);
        await tx.CommitAsync(token);
        return state;
    }

    public async Task<AccessOutcome> SaveMergeChangesAsync(string[]? references, long? id,
        Func<MergeState, AccessResult<MergeCommand>> validate, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        // Serialise role changes, proposals and decisions. Re-read both records after acquiring their locks.
        await db.ExecuteAsync(new CommandDefinition(AccessRepository.LockAccess, transaction: tx, cancellationToken: token));
        var calls = new MergeProcedures(tx, token);
        if (references is null)
        {
            var (proposals, _) = await FetchMergeMetadataAsync(db, tx, calls.BuildFetchMergeStateCommand(null, id), token);
            if (proposals.SingleOrDefault() is not { } pending)
                return AccessOutcome.Missing;

            references = [pending.Survivor, pending.Duplicate];
        }

        foreach (var reference in references.Order(StringComparer.Ordinal))
            await db.ExecuteAsync(new CommandDefinition(CustomerRepository.LockCustomer,
                new { reference }, tx, cancellationToken: token));

        var state = await FetchMergeSnapshotAsync(db, tx, id is null ? references : null, id, token);
        var result = validate(state);
        if (result.Outcome != AccessOutcome.Allowed)
            return result.Outcome;

        try
        {
            await db.ExecuteAsync(calls.BuildSaveMergeCommand(result.Data!));
            await tx.CommitAsync(token);
            return AccessOutcome.Allowed;
        }
        catch (PostgresException error) when (error.SqlState is PostgresErrorCodes.NoDataFound
            or PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure)
        {
            return AccessOutcome.Conflict;
        }
    }

    private static async Task<MergeState> FetchMergeSnapshotAsync(NpgsqlConnection db, NpgsqlTransaction tx,
        string[]? references, long? id, CancellationToken token)
    {
        var access = await AccessRepository.Snapshot(db, tx, token);
        var fetch = new MergeProcedures(tx, token).BuildFetchMergeStateCommand(references, id);
        var (proposals, customers) = await FetchMergeMetadataAsync(db, tx, fetch, token);
        var records = new Dictionary<string, CustomerRecord>();
        foreach (var customer in customers)
        {
            var record = await CustomerRepository.FetchCustomerInTransactionAsync(db, tx, new(null, null), customer.Reference, token);
            if (record?.Reference == customer.Reference)
                records.Add(customer.Reference, record);
        }
        return new(access, proposals, customers.ToDictionary(row => row.Reference), records);
    }

    private static async Task<(MergeRow[], MergeCustomer[])> FetchMergeMetadataAsync(NpgsqlConnection db,
        NpgsqlTransaction tx, CommandDefinition fetch, CancellationToken token)
    {
        await db.ExecuteAsync(fetch);
        const string sql = "FETCH ALL FROM proposals; FETCH ALL FROM merge_customers; CLOSE proposals; CLOSE merge_customers";
        using var result = await db.QueryMultipleAsync(new CommandDefinition(sql, transaction: tx, cancellationToken: token));
        var proposals = await result.ReadAsync<MergeRow>();
        var customers = await result.ReadAsync<MergeCustomer>();
        return (proposals.ToArray(), customers.ToArray());
    }
}
