using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class ProductVersionRepository(Lazy<NpgsqlDataSource> source) : IProductVersionRepository
{
    public async Task<IReadOnlyList<ProductVersion>> FetchProductVersionsAsync(CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        return await FetchVersionsAsync(db, null, token);
    }

    internal static async Task<ProductVersion[]> FetchVersionsAsync(NpgsqlConnection db, NpgsqlTransaction? tx,
        CancellationToken token)
    {
        var parameters = new DynamicParameters();
        parameters.Add("Versions", direction: ParameterDirection.Output);
        await db.ExecuteAsync(new CommandDefinition("pas.\"ProductVersion_f\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token));
        return parameters.Get<ProductVersion[]>("Versions");
    }

    public async Task<ProductVersion?> CreateProductDraftAsync(Func<AccessSnapshot, ProductVersion?> authorize,
        CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        await db.ExecuteAsync(TransactionLocks.SharedAccess(tx, token));
        var draft = authorize(await AccessRepository.Snapshot(db, tx, token));
        if (draft is null)
            return null;

        var parameters = new DynamicParameters();
        parameters.Add("Version", draft, DbType.Object);
        await db.ExecuteAsync(new CommandDefinition("pas.\"ProductVersion_u\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token));
        var rows = await FetchVersionsAsync(db, tx, token);
        var result = rows.Single(row => row.ProductVersionId == draft.ProductVersionId);
        await tx.CommitAsync(token);
        return result;
    }
}
