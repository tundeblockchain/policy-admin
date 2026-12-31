using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Repository.Interfaces;

namespace PolicyAdmin.Repository.Repositories;

public sealed class RateRepository(Lazy<NpgsqlDataSource> source) : IRateRepository
{
    public async Task<RateVersionSummary[]> FetchRateVersionsAsync(CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        return await FetchRateVersionsAsync(db, null, token);
    }

    internal static async Task<RateVersionSummary[]> FetchRateVersionsAsync(NpgsqlConnection db,
        NpgsqlTransaction? tx, CancellationToken token)
    {
        var parameters = new DynamicParameters();
        string[] outputs = ["RateVersionIds", "ProductVersionIds", "EffectiveFroms", "EffectiveTos", "Statuses", "RowCounts"];
        foreach (var name in outputs)
            parameters.Add(name, direction: ParameterDirection.Output);

        var command = new CommandDefinition("pas.\"RateVersion_f\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token);
        var rows = await db.FetchOutputsAsync(command);
        var ids = rows.Get<Guid[]>("RateVersionIds");
        var products = rows.Get<Guid[]>("ProductVersionIds");
        var starts = rows.Get<DateOnly[]>("EffectiveFroms");
        var ends = rows.Get<DateOnly[]>("EffectiveTos");
        var statuses = rows.Get<string[]>("Statuses");
        var counts = rows.Get<int[]>("RowCounts");
        // The procedure encodes open ends as PostgreSQL infinity in a non-nullable date array.
        return ids.Select((id, index) => new RateVersionSummary(id, products[index], starts[index],
            ends[index] == DateOnly.MaxValue ? null : ends[index], statuses[index], counts[index])).ToArray();
    }

    public async Task<bool> SaveRateDraftAsync(RateDraft draft, Func<AccessSnapshot, string?> authorize,
        CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        await db.ExecuteAsync(TransactionLocks.SharedAccess(tx, token));
        var username = authorize(await AccessRepository.Snapshot(db, tx, token));
        if (username is null)
            return false;

        await db.ExecuteAsync(BuildRateCommand(draft, username, tx, token));
        await tx.CommitAsync(token);
        return true;
    }

    private static CommandDefinition BuildRateCommand(RateDraft draft, string username, NpgsqlTransaction tx,
        CancellationToken token)
    {
        // A bulk import writes the full grid and its indexes in one transaction.
        const int bulkWriteTimeoutSeconds = 90;
        var version = draft.Version;
        var rows = draft.Entries;
        var parameters = new DynamicParameters();
        parameters.Add("ProductVersionId", version.ProductVersionId);
        parameters.Add("RateVersionId", version.RateVersionId);
        parameters.Add("EffectiveFrom", version.EffectiveFrom.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("EffectiveTo", version.EffectiveTo?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("FirstAges", rows.Select(r => r.FirstAge).ToArray());
        parameters.Add("FirstSmokers", rows.Select(r => r.FirstSmoker).ToArray());
        parameters.Add("SecondAges", rows.Select(r => r.SecondAge).ToArray());
        parameters.Add("SecondSmokers", rows.Select(r => r.SecondSmoker).ToArray());
        parameters.Add("Terms", rows.Select(r => r.TermYears).ToArray());
        parameters.Add("BenefitCodes", rows.Select(r => r.BenefitCode).ToArray());
        parameters.Add("CoverBands", rows.Select(r => r.CoverBand).ToArray());
        parameters.Add("AnnualRates", rows.Select(r => r.AnnualRate).ToArray());
        parameters.Add("ChangedBy", username);
        parameters.Add("Status", version.Status);
        return new("pas.\"RateVersion_u\"", parameters, tx, commandTimeout: bulkWriteTimeoutSeconds,
            commandType: CommandType.StoredProcedure,
            cancellationToken: token);
    }
}
