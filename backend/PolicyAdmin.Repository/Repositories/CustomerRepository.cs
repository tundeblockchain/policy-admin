using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class CustomerRepository(Lazy<NpgsqlDataSource> source) : ICustomerRepository
{
    // Namespace 28 is shared by customer moves, relationships and merges.
    internal const string LockCustomer = "SELECT pg_advisory_xact_lock(28, hashtext(@reference))";

    public async Task<CustomerSummary[]> SearchAsync(CustomerFilter filter, string search, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        await db.ExecuteAsync(new CustomerProcedures(tx, token).BuildSearchCommand(filter, search));
        var rows = await db.QueryAsync<CustomerSummary>(new CommandDefinition(
            "FETCH ALL FROM customer_results", transaction: tx, cancellationToken: token));
        await tx.CommitAsync(token);
        return rows.ToArray();
    }

    public async Task<CustomerRelationship[]?> FetchRelationshipsAsync(
        CustomerFilter filter, string reference, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var calls = new CustomerProcedures(tx, token);
        var visible = await db.QuerySingleAsync<bool>(calls.BuildFetchRelationshipsCommand(filter, reference));
        if (!visible)
            return null;

        var rows = await db.QueryAsync<CustomerRelationship>(new CommandDefinition(
            "FETCH ALL FROM customer_relationships", transaction: tx, cancellationToken: token));
        await tx.CommitAsync(token);
        return rows.ToArray();
    }

    public async Task<MatchCandidate[]> FetchMatchCandidatesAsync(MatchFilter filter, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        await db.ExecuteAsync(new CustomerProcedures(tx, token).BuildFetchMatchCandidatesCommand(filter));
        var rows = await db.QueryAsync<MatchCandidate>(new CommandDefinition(
            "FETCH ALL FROM customer_candidates", transaction: tx, cancellationToken: token));
        await tx.CommitAsync(token);
        return rows.ToArray();
    }

    public async Task<CustomerRecord?> FetchAsync(CustomerFilter filter, string reference, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var record = await FetchCustomerInTransactionAsync(db, tx, filter, reference, token);
        await tx.CommitAsync(token);
        return record;
    }

    internal static async Task<CustomerRecord?> FetchCustomerInTransactionAsync(NpgsqlConnection db, NpgsqlTransaction tx,
        CustomerFilter filter, string reference, CancellationToken token)
    {
        await db.ExecuteAsync(new CustomerProcedures(tx, token).BuildFetchCustomerCommand(filter, reference));
        using var result = await db.QueryMultipleAsync(new CommandDefinition(
            "FETCH ALL FROM customer_record; FETCH ALL FROM customer_addresses; CLOSE customer_record; CLOSE customer_addresses", transaction: tx, cancellationToken: token));
        var row = await result.ReadSingleOrDefaultAsync<CustomerRow>();
        var addresses = await result.ReadAsync<AddressRow>();
        return row?.ToRecord(addresses.Select(address => address.ToAddress()).ToArray());
    }

    private static async Task<string?> Authorize(NpgsqlConnection db, NpgsqlTransaction tx,
        Func<AccessSnapshot, string?> authorize, CancellationToken token)
    {
        // Keep role changes out of the transaction while determining the authenticated actor.
        await db.ExecuteAsync(new CommandDefinition("SELECT pg_advisory_xact_lock_shared(24)",
            transaction: tx, cancellationToken: token));
        return authorize(await AccessRepository.Snapshot(db, tx, token));
    }

    public async Task<AccessResult<CustomerReference>> RegisterAsync(Func<AccessSnapshot, string?> authorize,
        Func<long, (IndividualCustomer, CustomerAddress)> register, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        var actor = await Authorize(db, tx, authorize, token);
        if (actor is null)
            return new(AccessOutcome.Forbidden);

        var calls = new CustomerProcedures(tx, token);
        var (customer, initial) = register(await db.QuerySingleAsync<long>(calls.BuildAllocateReferenceCommand()));
        await db.ExecuteAsync(calls.BuildRegisterCommand(customer, actor));
        await db.ExecuteAsync(calls.BuildSaveAddressCommand(initial, actor, null));
        await tx.CommitAsync(token);
        return new(AccessOutcome.Allowed, new CustomerReference(customer.Reference));
    }

    public async Task<AccessOutcome> ChangeAddressAsync(Func<AccessSnapshot, string?> authorize, string reference,
        Func<CustomerAddress[], string, AddressAmendment?> amend, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        var actor = await Authorize(db, tx, authorize, token);
        if (actor is null)
            return AccessOutcome.Forbidden;

        await db.ExecuteAsync(new CommandDefinition(LockCustomer,
            new { reference }, tx, cancellationToken: token));
        var record = await FetchCustomerInTransactionAsync(db, tx, new(null, null), reference, token);
        if (record is null)
            return AccessOutcome.Missing;

        if (record.Reference != reference)
            return AccessOutcome.Conflict;

        var change = amend(record.Addresses, actor);
        if (change is null)
            return AccessOutcome.Conflict;

        var calls = new CustomerProcedures(tx, token);
        await db.ExecuteAsync(calls.BuildSaveAddressCommand(change.Replacement, actor, change.Previous.EffectiveFrom));
        await tx.CommitAsync(token);
        return AccessOutcome.Allowed;
    }
}
