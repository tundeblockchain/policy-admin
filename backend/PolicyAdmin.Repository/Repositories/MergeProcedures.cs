using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class MergeProcedures(NpgsqlTransaction transaction, CancellationToken token)
{
    private CommandDefinition Call(string name, object parameters) =>
        new(name, parameters, transaction, commandType: CommandType.StoredProcedure, cancellationToken: token);

    public CommandDefinition BuildFetchMergeStateCommand(string[]? references, long? id)
    {
        var parameters = new DynamicParameters(new { refs = references, proposal_id = id });
        parameters.Add("proposals", direction: ParameterDirection.Output);
        parameters.Add("customers", direction: ParameterDirection.Output);
        return Call("pas.\"CustomerMergeRows_f\"", parameters);
    }

    public CommandDefinition BuildSaveMergeCommand(MergeCommand command)
    {
        var row = command.Row;
        var request = Guid.NewGuid().ToString("N");
        if (command.Decision is null)
            return Call("pas.\"CustomerMerge_u\"", new
            {
                request_id = request,
                actor = command.Actor,
                subject = command.Subject,
                survivor = row.Survivor,
                duplicate = row.Duplicate,
                survivor_revision = row.SurvivorRevision,
                duplicate_revision = row.DuplicateRevision,
                selected_fields = row.SelectedFields,
                duplicate_fields = row.DuplicateFields
            });

        return Call("pas.\"CustomerMergeDecision_u\"", new
        {
            request_id = request,
            actor = command.Actor,
            subject = command.Subject,
            proposal_id = row.Id,
            expected_revision = row.Revision,
            decision = command.Decision,
            reason = command.Reason
        });
    }
}
