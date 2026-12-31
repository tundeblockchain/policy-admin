using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class CustomerRepository(Lazy<NpgsqlDataSource> source) : ICustomerRepository
{
    public async Task<CustomerSummary[]> SearchAsync(CustomerFilter filter, string search, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        var command = new CustomerProcedures(tx, token).BuildSearchCommand(filter, search);
        var rows = await db.FetchOutputsAsync(command);
        await tx.CommitAsync(token);
        return rows.Get<CustomerSummary[]>("customers");
    }

    public async Task<CustomerRelationship[]?> FetchRelationshipsAsync(
        CustomerFilter filter, string reference, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var calls = new CustomerProcedures(tx, token);
        var rows = await db.FetchOutputsAsync(calls.BuildFetchRelationshipsCommand(filter, reference));
        await tx.CommitAsync(token);
        return rows.Get<bool>("source_visible") ? rows.Get<CustomerRelationship[]>("relationships") : null;
    }

    public async Task<MatchCandidate[]> FetchMatchCandidatesAsync(MatchFilter filter, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        var command = new CustomerProcedures(tx, token).BuildFetchMatchCandidatesCommand(filter);
        var rows = await db.FetchOutputsAsync(command);
        await tx.CommitAsync(token);
        return rows.Get<MatchCandidate[]>("candidates");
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
        var command = new CustomerProcedures(tx, token).BuildFetchCustomerCommand(filter, reference);
        var rows = await db.FetchOutputsAsync(command);
        var row = rows.Get<CustomerRow[]>("customer").SingleOrDefault();
        var addresses = rows.Get<AddressRow[]>("addresses");
        return row?.ToRecord(addresses.Select(address => address.ToAddress()).ToArray());
    }

    private static async Task<string?> Authorize(NpgsqlConnection db, NpgsqlTransaction tx,
        Func<AccessSnapshot, string?> authorize, CancellationToken token)
    {
        // Keep role changes out of the transaction while determining the authenticated actor.
        await db.ExecuteAsync(TransactionLocks.SharedAccess(tx, token));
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

        await db.ExecuteAsync(TransactionLocks.Customer(reference, tx, token));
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
