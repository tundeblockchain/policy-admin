using System.Data;
using Dapper;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed partial class QuoteTransaction
{
    // The caller authorises this quote before reading its restricted history under the access lock.
    public async Task<UnderwritingActionRow[]> FetchUnderwritingActionsAsync(Guid quoteId)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("Actions", direction: ParameterDirection.Output);
        var result = await db.FetchOutputsAsync(Procedure("pas.\"UnderwritingAction_f\"", args));
        return result.Get<UnderwritingActionRow[]>("Actions");
    }

    // Read bytes only after separate authorisation for the exact attachment revision.
    public async Task<byte[]?> FetchEvidenceContentAsync(Guid quoteId, int revision)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("Revision", revision);
        args.Add("Content", dbType: DbType.Binary, direction: ParameterDirection.Output);
        var result = await db.FetchOutputsAsync(Procedure("pas.\"EvidenceContent_f\"", args));
        return result.Get<byte[]?>("Content");
    }

    // Use the whole quote's revision even when moving from one submission to its amendment.
    public Task SaveUnderwritingActionAsync(Guid quoteId, int expectedRevision, UnderwritingActionRow action)
    {
        var args = new DynamicParameters();
        args.Add("QuoteId", quoteId);
        args.Add("ExpectedRevision", expectedRevision);
        args.Add("Action", action with
        {
            ExpiresAt = action.ExpiresAt?.ToUniversalTime(), DateModified = default, Terms = action.Terms ?? []
        }, DbType.Object);
        return db.ExecuteAsync(Procedure("pas.\"UnderwritingAction_u\"", args));
    }
}
