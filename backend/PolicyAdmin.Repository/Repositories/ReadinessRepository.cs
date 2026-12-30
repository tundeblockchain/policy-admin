using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class ReadinessRepository(Lazy<NpgsqlDataSource> dataSource) : IReadinessRepository
{
    public async Task<bool> CheckAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.Value.OpenConnectionAsync(cancellationToken);
        var probe = await connection.QuerySingleAsync<AccessProfile>(
            Procedures.FetchProfile(null, cancellationToken));
        return probe.DisplayName is null;
    }
}
