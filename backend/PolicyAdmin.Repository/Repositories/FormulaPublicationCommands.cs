using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal static class FormulaPublicationCommands
{
    internal static async Task<PublicationState> FetchFormulaStateAsync(NpgsqlConnection db,
        NpgsqlTransaction tx, PublicationState state, CancellationToken token)
    {
        var attempts = new DynamicParameters();
        attempts.Add("ProductVersionId", null, DbType.Guid);
        attempts.Add("Rows", direction: ParameterDirection.Output);
        await db.FetchOutputsAsync(new CommandDefinition("pas.\"FormulaPublication_f\"", attempts, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token));

        var evidence = new DynamicParameters();
        evidence.Add("ProductVersionId", null, DbType.Guid);
        evidence.Add("FormulaVersionIds", direction: ParameterDirection.Output);
        evidence.Add("Formulas", direction: ParameterDirection.Output);
        await db.FetchOutputsAsync(new CommandDefinition("pas.\"FormulaEvidence_f\"", evidence, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token));
        return state with
        {
            FormulaRows = attempts.Get<FormulaPublicationRow[]>("Rows"),
            Formulas = evidence.Get<FormulaVersion[]>("Formulas"),
            SimulatedFormulaIds = evidence.Get<Guid[]>("FormulaVersionIds")
        };
    }

    internal static CommandDefinition BuildWriteCommand(FormulaPublicationWrite write, NpgsqlTransaction tx,
        CancellationToken token)
    {
        var args = new DynamicParameters();
        args.Add("Id", write.Id);
        args.Add("FormulaVersionId", write.FormulaVersionId);
        args.Add("EffectiveFrom", write.EffectiveFrom.ToDateTime(TimeOnly.MinValue), DbType.Date);
        args.Add("EffectiveTo", write.EffectiveTo?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        args.Add("Status", write.Status);
        args.Add("ActorUid", write.ActorUid);
        args.Add("ActorName", write.ActorName);
        args.Add("Reason", write.Reason, DbType.String);
        args.Add("CheckerUid", write.CheckerUid, DbType.String);
        args.Add("Checker", write.Checker, DbType.String);
        args.Add("Revision", write.Revision, DbType.Int64);
        args.Add("ProductClosureId", write.ProductClosureId, DbType.Guid);
        args.Add("FormulaSuccessorId", write.FormulaSuccessorId, DbType.Guid);
        args.Add("EventID", dbType: DbType.Int64, direction: ParameterDirection.Output);
        return new("pas.\"FormulaPublication_u\"", args, tx, commandType: CommandType.StoredProcedure,
            cancellationToken: token);
    }
}
