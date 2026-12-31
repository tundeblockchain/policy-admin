using System.Data;
using Dapper;
using Npgsql;

namespace PolicyAdmin.Repository.Repositories;

internal static class ProcedureOutputs
{
    internal static async Task<DynamicParameters> FetchOutputsAsync(this NpgsqlConnection connection,
        CommandDefinition command)
    {
        if (command.CommandType != CommandType.StoredProcedure || command.Parameters is not DynamicParameters outputs)
            throw new ArgumentException("Expected a stored procedure with named outputs.", nameof(command));

        await connection.ExecuteAsync(command);
        return outputs;
    }
}
