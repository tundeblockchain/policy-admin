using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class PersonalRelationshipRepository(Lazy<NpgsqlDataSource> source) : IPersonalRelationshipRepository
{
    public async Task<RelationshipSnapshot> FetchPersonalRelationshipsAsync(CustomerFilter scope, string reference,
        CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var snapshot = await FetchRelationshipSnapshotAsync(db, tx, scope, reference, token);
        await tx.CommitAsync(token);
        return snapshot;
    }

    internal static async Task<RelationshipSnapshot> FetchRelationshipSnapshotAsync(NpgsqlConnection db,
        NpgsqlTransaction tx, CustomerFilter scope, string reference, CancellationToken token)
    {
        var parameters = new DynamicParameters();
        parameters.Add("source_reference", reference, DbType.String);
        parameters.Add("brokerage_id", scope.BrokerageId, DbType.String);
        parameters.Add("assigned_subject", scope.AssignedSubject, DbType.String);
        parameters.Add("current_reference", direction: ParameterDirection.Output);
        parameters.Add("relationships", direction: ParameterDirection.Output);
        var command = new CommandDefinition("pas.\"PersonalRelationship_f\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token);
        var rows = await db.FetchOutputsAsync(command);
        return new(rows.Get<string?>("current_reference"), rows.Get<PersonalRelationshipRow[]>("relationships"));
    }

    public async Task<AccessOutcome> SavePersonalRelationshipAsync(string reference, string relatedReference,
        Func<AccessSnapshot, RelationshipSnapshot, string?, AccessResult<RelationshipWrite>> authorize,
        CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        await db.ExecuteAsync(TransactionLocks.SharedAccess(tx, token));
        // Use the same order as customer merges, even when editing the reciprocal view.
        foreach (var endpoint in new[] { reference, relatedReference }.Order(StringComparer.Ordinal))
            await db.ExecuteAsync(TransactionLocks.Customer(endpoint, tx, token));

        var grants = await AccessRepository.Snapshot(db, tx, token);
        var scope = new CustomerFilter(null, null);
        var current = await FetchRelationshipSnapshotAsync(db, tx, scope, reference, token);
        var related = await FetchRelationshipSnapshotAsync(db, tx, scope, relatedReference, token);
        var decision = authorize(grants, current, related.CurrentReference);
        if (decision.Outcome != AccessOutcome.Allowed)
            return decision.Outcome;

        try
        {
            await db.ExecuteAsync(BuildSaveRelationshipCommand(tx, decision.Data!, token));
            await tx.CommitAsync(token);
            return AccessOutcome.Allowed;
        }
        catch (PostgresException error) when (error.SqlState is PostgresErrorCodes.NoDataFound
            or PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.SerializationFailure)
        {
            return AccessOutcome.Conflict;
        }
    }

    private static CommandDefinition BuildSaveRelationshipCommand(NpgsqlTransaction tx,
        RelationshipWrite write, CancellationToken token)
    {
        var parameters = new DynamicParameters();
        parameters.Add("request_id", Guid.NewGuid().ToString("N"));
        parameters.Add("actor", write.Actor);
        parameters.Add("link_id", write.Id);
        parameters.Add("source_reference", write.Reference);
        parameters.Add("target_reference", write.RelatedReference);
        parameters.Add("relationship_type", write.Type);
        parameters.Add("starts", write.EffectiveFrom.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("ends_exclusive", write.EffectiveUntilExclusive?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("expected_revision", write.ExpectedRevision, DbType.Int64);
        return new("pas.\"PersonalRelationship_u\"", parameters, tx,
            commandType: CommandType.StoredProcedure, cancellationToken: token);
    }
}
