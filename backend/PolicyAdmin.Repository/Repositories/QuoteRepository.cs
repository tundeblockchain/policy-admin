using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class QuoteRepository(Lazy<NpgsqlDataSource> source) : IQuoteRepository
{
    public Task<T> ExecuteQuoteAsync<T>(Func<PublicationState, IQuoteTransaction, Task<T>> calculate,
        CancellationToken token) => ExecuteAsync(calculate, token, exclusive: false);

    public Task<T> ExecuteQuoteChangeAsync<T>(Func<PublicationState, IQuoteTransaction, Task<T>> change,
        CancellationToken token) => ExecuteAsync(change, token, exclusive: true);

    private async Task<T> ExecuteAsync<T>(Func<PublicationState, IQuoteTransaction, Task<T>> calculate,
        CancellationToken token, bool exclusive)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
        // Publication and permission changes take the exclusive lock. Read only after the lock is held.
        await db.ExecuteAsync(exclusive ? TransactionLocks.Access(tx, token) : TransactionLocks.SharedAccess(tx, token));
        var state = await PublicationRepository.FetchSnapshotAsync(db, tx, token);
        var result = await calculate(state, new QuoteTransaction(db, tx, token));
        await tx.CommitAsync(token);
        return result;
    }
}

internal sealed partial class QuoteTransaction(NpgsqlConnection db, NpgsqlTransaction tx, CancellationToken token)
    : IQuoteTransaction
{
    private CommandDefinition Procedure(string name, object parameters) =>
        new(name, parameters, tx, commandType: CommandType.StoredProcedure, cancellationToken: token);

    public async Task<CustomerRecord?> FetchCustomerAsync(CustomerFilter scope, string reference)
    {
        await db.ExecuteAsync(TransactionLocks.Customer(reference, tx, token));
        return await CustomerRepository.FetchCustomerInTransactionAsync(db, tx, scope, reference, token);
    }

    public async Task<SimulationRate[]> FetchRatesAsync(Guid rateVersionId, SimulationKey[] keys)
    {
        var args = new DynamicParameters();
        args.Add("RateVersionId", rateVersionId);
        args.Add("Keys", keys);
        args.Add("Rates", direction: ParameterDirection.Output);
        var result = await db.FetchOutputsAsync(Procedure("pas.\"SimulationRate_f\"", args));
        return result.Get<SimulationRate[]>("Rates");
    }

    public async Task<long> AllocateQuotationNumberAsync()
    {
        var args = new DynamicParameters();
        args.Add("Number", dbType: DbType.Int64, direction: ParameterDirection.Output);
        var result = await db.FetchOutputsAsync(Procedure("pas.\"QuotationNumber_f\"", args));
        return result.Get<long>("Number");
    }

    public Task SaveQuoteAsync(QuoteRow quote, CoverRow[] covers, BreakdownRow[] benefits)
    {
        var args = new DynamicParameters();
        args.Add("Quote", quote, DbType.Object);
        args.Add("Covers", covers);
        args.Add("Benefits", benefits);
        return db.ExecuteAsync(Procedure("pas.\"Quotation_u\"", args));
    }

    public async Task<StoredQuote[]> FetchQuotesAsync(CustomerFilter scope)
    {
        var args = new DynamicParameters();
        args.Add("BrokerageId", scope.BrokerageId, DbType.String);
        args.Add("AssignedSubject", scope.AssignedSubject, DbType.String);
        args.Add("Quotes", direction: ParameterDirection.Output);
        var result = await db.FetchOutputsAsync(Procedure("pas.\"Quotation_f\"", args));
        return result.Get<StoredQuote[]>("Quotes");
    }

    public Task SaveRevisionAsync(Guid quoteId, Guid? parentId, QuoteRelation relation, DateTimeOffset expiresAt,
        string changedBy)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("ParentId", parentId, DbType.Guid);
        args.Add("Relation", (int)relation);
        args.Add("ExpiresAt", expiresAt.ToUniversalTime(), DbType.DateTimeOffset);
        args.Add("ChangedBy", changedBy);
        return db.ExecuteAsync(Procedure("pas.\"QuoteRevision_u\"", args));
    }

    public Task SaveActionAsync(Guid quoteId, QuoteStatus action, string? applicationReference, string changedBy)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("Action", (int)action);
        args.Add("ActionName", action.ToString());
        args.Add("ApplicationReference", applicationReference, DbType.String);
        args.Add("ChangedBy", changedBy);
        return db.ExecuteAsync(Procedure("pas.\"QuoteAction_u\"", args));
    }

    public async Task<long> AllocateApplicationNumberAsync()
    {
        var args = new DynamicParameters();
        args.Add("Number", dbType: DbType.Int64, direction: ParameterDirection.Output);
        var result = await db.FetchOutputsAsync(Procedure("pas.\"ApplicationNumber_f\"", args));
        return result.Get<long>("Number");
    }
}
