using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class RateReviewRepository(Lazy<NpgsqlDataSource> source) : IRateReviewRepository
{
    // Large exports join two complete grids in bounded batches.
    private const int ReviewTimeoutSeconds = 90;

    public async Task<PublicationRateRows> FetchPublicationRatesAsync(PublicationRateQuery query, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        var parameters = new DynamicParameters();
        parameters.Add("RateVersionId", query.RateVersionId, DbType.Guid);
        parameters.Add("PreviousRateVersionId", query.PreviousRateVersionId, DbType.Guid);
        parameters.Add("Age", query.Filter.Age, DbType.Int32);
        parameters.Add("Smoker", query.Filter.Smoker, DbType.Boolean);
        parameters.Add("TermYears", query.Filter.TermYears, DbType.Int32);
        parameters.Add("BenefitCode", query.Filter.BenefitCode, DbType.String);
        parameters.Add("CoverBand", query.Filter.CoverBand, DbType.String);
        parameters.Add("Skip", query.Skip, DbType.Int32);
        parameters.Add("Take", query.Take, DbType.Int32);
        parameters.Add("Rows", direction: ParameterDirection.Output);
        parameters.Add("Total", direction: ParameterDirection.Output);
        var command = new CommandDefinition("pas.\"PublicationRates_f\"", parameters,
            commandType: CommandType.StoredProcedure, commandTimeout: ReviewTimeoutSeconds, cancellationToken: token);
        var result = await db.FetchOutputsAsync(command);
        return new(result.Get<long>("Total"), result.Get<PublicationRate[]>("Rows"));
    }
}
