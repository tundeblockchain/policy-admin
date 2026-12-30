using Dapper;
using Npgsql;

namespace PolicyAdmin.Api;

internal interface IReadinessRepository
{
    Task<bool> CheckAsync(CancellationToken cancellationToken);
}

internal sealed class ReadinessRepository(Lazy<NpgsqlDataSource> dataSource) : IReadinessRepository
{
    public async Task<bool> CheckAsync(CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.Value.OpenConnectionAsync(cancellationToken);
        // A null UID cannot match a user. The procedure must still execute and return one null OUT value.
        var probe = new CommandDefinition(
            """CALL pas."Profile_f"(@Uid, NULL)""",
            new { Uid = (string?)null },
            commandTimeout: 3,
            cancellationToken: cancellationToken);
        var result = await connection.QuerySingleAsync<string?>(probe);
        return result is null;
    }
}
