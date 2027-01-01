using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class QuestionnairePublicationRepository(Lazy<NpgsqlDataSource> source)
    : IQuestionnairePublicationRepository
{
    public async Task<QuestionnairePublicationState> FetchPublicationsAsync(CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var snapshot = await FetchSnapshotAsync(db, tx, token);
        await tx.CommitAsync(token);
        return snapshot;
    }

    public async Task<AccessOutcome> ChangePublicationAsync(
        Func<QuestionnairePublicationState, QuestionnairePublicationDecision> decide, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
        // Read after acquiring the same lock as role changes. Concurrent submissions then see the first attempt.
        await db.ExecuteAsync(TransactionLocks.Access(tx, token));
        var decision = decide(await FetchSnapshotAsync(db, tx, token));
        if (decision.Outcome != AccessOutcome.Allowed)
            return decision.Outcome;

        var write = decision.Write ?? throw new InvalidOperationException("Missing questionnaire publication.");
        try
        {
            await db.ExecuteAsync(BuildPublicationCommand(write, tx, token));
            await tx.CommitAsync(token);
            return AccessOutcome.Allowed;
        }
        catch (PostgresException error) when (error.SqlState is PostgresErrorCodes.SerializationFailure
            or PostgresErrorCodes.UniqueViolation)
        {
            return AccessOutcome.Conflict;
        }
    }

    internal static async Task<QuestionnairePublicationState> FetchSnapshotAsync(NpgsqlConnection db,
        NpgsqlTransaction tx, CancellationToken token)
    {
        var access = await AuthorityRepository.Snapshot(db, tx, token);
        var parameters = new DynamicParameters();
        parameters.Add("Rows", direction: ParameterDirection.Output);
        parameters.Add("Questionnaires", direction: ParameterDirection.Output);
        parameters.Add("Rules", direction: ParameterDirection.Output);
        var result = await db.FetchOutputsAsync(new CommandDefinition("pas.\"QuestionnairePublication_f\"",
            parameters, tx, commandType: CommandType.StoredProcedure, cancellationToken: token));
        return new(access, result.Get<QuestionnairePublicationRow[]>("Rows"),
            result.Get<QuestionnaireRow[]>("Questionnaires"), result.Get<RuleVersionRow[]>("Rules"));
    }

    private static CommandDefinition BuildPublicationCommand(QuestionnairePublicationWrite write,
        NpgsqlTransaction tx, CancellationToken token)
    {
        var attempt = write.Attempt;
        var parameters = new DynamicParameters();
        parameters.Add("Id", attempt.Id);
        parameters.Add("QuestionnaireVersionId", write.QuestionnaireVersionId);
        parameters.Add("RuleVersionId", write.RuleVersionId);
        parameters.Add("Status", attempt.Status);
        parameters.Add("Revision", attempt.Revision, DbType.Int64);
        parameters.Add("ActorUid", attempt.ActorUid);
        parameters.Add("ActorName", attempt.ActorName);
        parameters.Add("Reason", attempt.Reason, DbType.String);
        parameters.Add("Checker", attempt.CheckerName, DbType.String);
        parameters.Add("CheckerUid", attempt.CheckerUid, DbType.String);
        return new("pas.\"QuestionnairePublication_u\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token);
    }
}
