using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class FormulaRepository(Lazy<NpgsqlDataSource> source) : IFormulaRepository
{
    private static CommandDefinition Procedure(string name, DynamicParameters args, CancellationToken token,
        NpgsqlTransaction? tx = null) =>
        new(name, args, tx, commandType: CommandType.StoredProcedure, cancellationToken: token);

    public async Task<FormulaVersion[]> FetchFormulasAsync(Guid productId, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        return await FetchVersionsAsync(db, productId, token);
    }

    private static async Task<FormulaVersion[]> FetchVersionsAsync(NpgsqlConnection db, Guid productId,
        CancellationToken token, NpgsqlTransaction? tx = null)
    {
        var args = new DynamicParameters();
        args.Add("ProductVersionId", productId);
        args.Add("Versions", direction: ParameterDirection.Output);
        var rows = await db.FetchOutputsAsync(Procedure("pas.\"FormulaVersion_f\"", args, token, tx));
        return rows.Get<FormulaVersion[]>("Versions");
    }

    public async Task<SimulationRate[]> FetchRatesAsync(Guid rateId, SimulationKey[] keys, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        var args = new DynamicParameters();
        args.Add("RateVersionId", rateId);
        args.Add("Keys", keys);
        args.Add("Rates", direction: ParameterDirection.Output);
        var rows = await db.FetchOutputsAsync(Procedure("pas.\"SimulationRate_f\"", args, token));
        return rows.Get<SimulationRate[]>("Rates");
    }

    public async Task<SimulationHeader[]> FetchBatchesAsync(Guid productId, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        var rows = await FetchHistoryAsync(db, productId, null, token);
        return rows.Get<SimulationHeader[]>("Batches");
    }

    public async Task<SimulationDetail?> FetchSimulationAsync(Guid productId, Guid batchId, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        return ReadDetail(await FetchHistoryAsync(db, productId, batchId, token));
    }

    private static async Task<DynamicParameters> FetchHistoryAsync(NpgsqlConnection db, Guid productId, Guid? batchId,
        CancellationToken token, NpgsqlTransaction? tx = null)
    {
        var args = new DynamicParameters();
        args.Add("ProductVersionId", productId);
        args.Add("BatchId", batchId, DbType.Guid);
        foreach (var name in new[] { "Batches", "Scenarios", "Covers", "Results", "Benefits" })
            args.Add(name, direction: ParameterDirection.Output);
        return await db.FetchOutputsAsync(Procedure("pas.\"SimulationBatch_f\"", args, token, tx));
    }

    private static SimulationDetail? ReadDetail(DynamicParameters rows) =>
        rows.Get<SimulationHeader[]>("Batches").SingleOrDefault() is { } header
            ? new(header, rows.Get<ScenarioRow[]>("Scenarios"), rows.Get<CoverRow[]>("Covers"),
                rows.Get<PremiumRow[]>("Results"), rows.Get<BreakdownRow[]>("Benefits"))
            : null;

    public Task<FormulaVersion?> SaveFormulaAsync(FormulaVersion formula, Func<AccessSnapshot, string?> authorize,
        CancellationToken token) =>
        SaveAsync<FormulaVersion>(authorize, async (db, tx, username) =>
        {
            var args = new DynamicParameters();
            args.Add("FormulaVersionId", formula.FormulaVersionId);
            args.Add("ProductVersionId", formula.ProductVersionId);
            args.Add("PolicyFeeGbp", formula.PolicyFeeGbp);
            args.Add("MinimumAnnualGbp", formula.MinimumAnnualGbp);
            args.Add("Rounding", formula.Rounding);
            args.Add("Benefits", formula.Benefits);
            args.Add("ChangedBy", username);
            await db.ExecuteAsync(Procedure("pas.\"FormulaVersion_u\"", args, token, tx));
            var versions = await FetchVersionsAsync(db, formula.ProductVersionId, token, tx);
            return versions.Single(v => v.FormulaVersionId == formula.FormulaVersionId);
        }, token);

    public Task<SimulationDetail?> SaveSimulationAsync(SimulationDetail simulation,
        Func<AccessSnapshot, string?> authorize, CancellationToken token) =>
        SaveAsync<SimulationDetail>(authorize, async (db, tx, username) =>
        {
            var batch = simulation.Batch;
            var args = new DynamicParameters();
            args.Add("BatchId", batch.BatchId);
            args.Add("ProductVersionId", batch.ProductVersionId);
            args.Add("CurrentFormulaVersionId", batch.CurrentFormulaVersionId);
            args.Add("CurrentRateVersionId", batch.CurrentRateVersionId);
            args.Add("ProposedFormulaVersionId", batch.ProposedFormulaVersionId);
            args.Add("ProposedRateVersionId", batch.ProposedRateVersionId);
            args.Add("Scenarios", simulation.Scenarios);
            args.Add("Covers", simulation.Covers);
            args.Add("Results", simulation.Results);
            args.Add("Benefits", simulation.Benefits);
            args.Add("ChangedBy", username);
            await db.ExecuteAsync(Procedure("pas.\"SimulationBatch_u\"", args, token, tx));
            var rows = await FetchHistoryAsync(db, batch.ProductVersionId, batch.BatchId, token, tx);
            return ReadDetail(rows) ?? throw new DataException("Missing saved simulation.");
        }, token);

    private async Task<T?> SaveAsync<T>(Func<AccessSnapshot, string?> authorize,
        Func<NpgsqlConnection, NpgsqlTransaction, string, Task<T>> write, CancellationToken token) where T : class
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        await db.ExecuteAsync(TransactionLocks.SharedAccess(tx, token));
        var username = authorize(await AccessRepository.Snapshot(db, tx, token));
        if (username is null)
            return null;

        var saved = await write(db, tx, username);
        await tx.CommitAsync(token);
        return saved;
    }
}
