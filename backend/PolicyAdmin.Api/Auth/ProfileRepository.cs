using System.Text.Json;
using Dapper;
using Npgsql;

namespace PolicyAdmin.Api.Auth;

public sealed record AccessProfile(string DisplayName, string[] Roles, string[] Permissions, string? BrokerageId);

public interface IProfileRepository
{
    Task<AccessProfile?> FindAsync(string subject, CancellationToken cancellation);
}

internal sealed class ProfileRepository(Lazy<NpgsqlDataSource> source) : IProfileRepository
{
    private sealed record ProfileRow(string? Profile);

    public async Task<AccessProfile?> FindAsync(string subject, CancellationToken cancellation)
    {
        var command = new CommandDefinition(
            """CALL pas."Profile_f"(@Uid, NULL)""",
            new { Uid = subject }, commandTimeout: 3, cancellationToken: cancellation);
        await using var connection = await source.Value.OpenConnectionAsync(cancellation);
        var row = await connection.QuerySingleAsync<ProfileRow>(command);
        return row.Profile is null ? null : JsonSerializer.Deserialize<AccessProfile>(row.Profile, JsonSerializerOptions.Web);
    }
}
