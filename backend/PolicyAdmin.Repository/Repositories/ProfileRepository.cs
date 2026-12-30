using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class ProfileRepository(Lazy<NpgsqlDataSource> source) : IProfileRepository
{
    public async Task<AccessProfile?> FindAsync(string subject, CancellationToken cancellation)
    {
        await using var connection = await source.Value.OpenConnectionAsync(cancellation);
        var profile = await connection.QuerySingleAsync<AccessProfile>(
            Procedures.FetchProfile(subject, cancellation));

        // PostgreSQL returns a row of null OUT fields for a missing or inactive profile.
        return profile.DisplayName is null ? null : profile;
    }
}
