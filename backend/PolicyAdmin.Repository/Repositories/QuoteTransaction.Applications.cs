using System.Data;
using Dapper;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed partial class QuoteTransaction
{
    // Read the catalogue under the same access lock as the authorised quote and the draft insert.
    public Task<QuestionnairePublicationState> FetchQuestionnairePublicationsAsync() =>
        QuestionnairePublicationRepository.FetchSnapshotAsync(db, tx, token);

    public async Task<ApplicationDraftRow?> FetchApplicationDraftAsync(Guid quoteId)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("ApplicationReference", dbType: DbType.String, direction: ParameterDirection.Output);
        args.Add("QuestionnaireVersionId", dbType: DbType.Guid, direction: ParameterDirection.Output);
        args.Add("ExpiresAt", dbType: DbType.DateTimeOffset, direction: ParameterDirection.Output);
        args.Add("ChangedBy", dbType: DbType.String, direction: ParameterDirection.Output);
        args.Add("DateModified", dbType: DbType.DateTimeOffset, direction: ParameterDirection.Output);
        var row = await db.FetchOutputsAsync(Procedure("pas.\"ApplicationDraft_f\"", args));
        if (row.Get<string?>("ApplicationReference") is not { } reference)
            return null;

        // Npgsql reads PostgreSQL timestamptz output parameters as UTC DateTime.
        return new(quoteId, reference, row.Get<Guid>("QuestionnaireVersionId"), row.Get<DateTime>("ExpiresAt"),
            row.Get<string>("ChangedBy"), row.Get<DateTime>("DateModified"));
    }

    public Task SaveApplicationDraftAsync(Guid quoteId, string applicationReference, Guid questionnaireVersionId,
        DateTimeOffset expiresAt, string changedBy)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("ApplicationReference", applicationReference);
        args.Add("QuestionnaireVersionId", questionnaireVersionId);
        args.Add("ExpiresAt", expiresAt.ToUniversalTime(), DbType.DateTimeOffset);
        args.Add("ChangedBy", changedBy);
        return db.ExecuteAsync(Procedure("pas.\"ApplicationDraft_u\"", args));
    }

    public async Task<ApplicationRevisionRow[]> FetchApplicationRevisionsAsync(Guid quoteId)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("Revisions", direction: ParameterDirection.Output);
        var rows = await db.FetchOutputsAsync(Procedure("pas.\"ApplicationRevision_f\"", args));
        return rows.Get<ApplicationRevisionRow[]>("Revisions");
    }

    // Append the complete snapshot under the same lock as authorisation, rule selection and assessment.
    public Task SaveApplicationRevisionAsync(Guid quoteId, int expectedRevision, Guid? submissionId,
        ApplicationLifeRow[] lives, string changedBy)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("ExpectedRevision", expectedRevision);
        args.Add("SubmissionId", submissionId, DbType.Guid);
        args.Add("Lives", lives);
        args.Add("ChangedBy", changedBy);
        return db.ExecuteAsync(Procedure("pas.\"ApplicationRevision_u\"", args));
    }
}
