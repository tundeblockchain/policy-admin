using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using static PolicyAdmin.Repository.Models.AccessOutcome;

namespace PolicyAdmin.Service.Applications;

internal sealed partial class ApplicationService
{
    public Task<AccessResult<EvidenceDownload>> DownloadEvidenceAsync(AccessActor actor, string reference,
        UnderwritingRequest request, CancellationToken token) =>
        ExecuteScopedAsync<EvidenceDownload>(actor, reference, token, async (tx, access, source, state) =>
        {
            // Resolve permissions, linked lives and revision again before fetching any bytes.
            var manager = UnderwritingAccess.Resolve(actor, state.Access, access, source.Saved, approvals ?? new());
            if (manager is not { Manage: true })
                return new(Forbidden);
            if (request.RelatedRevision is not int revision || revision <= 0 || request.Revision == null ||
                request.ApplicationRevision == null ||
                request != new UnderwritingRequest(request.Revision, request.ApplicationRevision, RelatedRevision: revision))
                return new(Invalid);

            var quote = source.Saved.Quote.QuoteId;
            var draft = await tx.FetchApplicationDraftAsync(quote);
            if (draft == null || draft.QuoteId != quote || draft.ApplicationReference != reference)
                return new(Missing);

            var revisions = await tx.FetchApplicationRevisionsAsync(quote);
            var current = revisions.MaxBy(r => r.Revision);
            if (current?.SubmissionId == null || current.Revision != request.ApplicationRevision)
                return new(Conflict);

            var actions = await tx.FetchUnderwritingActionsAsync(quote);
            if (actions.MaxBy(a => a.Revision)?.Revision != request.Revision)
                return new(Conflict);

            var file = actions.SingleOrDefault(a => a.Revision == revision &&
                a.Kind == (int)UnderwritingOperation.Attach && a.RelatedRevision.HasValue);
            if (file?.FileName is null || file.MediaType is null)
                return new(Missing);

            token.ThrowIfCancellationRequested();
            var content = await tx.FetchEvidenceContentAsync(quote, revision);
            if (content is null || !EvidenceFile.Valid(file.FileName, file.MediaType, content))
                return new(Unavailable);
            return new(Allowed, new(file.FileName, file.MediaType, content));
        });
}
