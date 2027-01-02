using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Quotations;
using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.Service.Applications;

internal sealed partial class ApplicationService(IQuoteRepository repository, ApplicationSettings settings,
    TimeProvider? clock = null, IQuestionnaireService? engine = null, DemoApprovals? approvals = null) : IApplicationService
{
    private const string Prefix = "APP-";
    private readonly TimeProvider time = clock ?? TimeProvider.System;

    public Task<AccessResult<ApplicationSummary>> OpenApplicationAsync(AccessActor actor, string reference,
        CancellationToken token) => ExecuteScopedAsync<ApplicationSummary>(actor, reference, token,
            (tx, access, source, _) => OpenLockedAsync(reference, tx, access, source, token));

    public Task<AccessResult<UnderwritingSummary>> ProcessUnderwritingAsync(AccessActor actor, string reference,
        UnderwritingOperation operation, UnderwritingRequest request, CancellationToken token) =>
        ExecuteScopedAsync<UnderwritingSummary>(actor, reference, token, (tx, access, source, state) =>
            new UnderwritingWorkflow(time, settings, approvals ?? new()).ProcessAsync(tx, access, actor,
                state, source, reference, operation, request, token));

    public Task<AccessResult<DisclosureSummary>> ProcessDisclosureAsync(AccessActor actor, string reference,
        DisclosureOperation operation, DisclosureRequest request, CancellationToken token) =>
        ExecuteScopedAsync<DisclosureSummary>(actor, reference, token, (tx, access, source, _) =>
            new DisclosureWorkflow(engine ?? new QuestionnaireService(), time, settings)
                .ProcessAsync(tx, access, source.Saved.Quote, reference, operation, request, token));

    private async Task<AccessResult<T>> ExecuteScopedAsync<T>(AccessActor actor, string reference,
        CancellationToken token, Func<IQuoteTransaction, QuoteAccess, VisibleQuote, PublicationState, Task<AccessResult<T>>> run)
        where T : class
    {
        token.ThrowIfCancellationRequested();
        if (!actor.Profile.Permissions.Contains(AccessPolicy.ApplicationsManage) || !QuoteAccess.CanCalculate(actor, true))
            return new(AccessOutcome.Forbidden);
        if (string.IsNullOrEmpty(reference) || !reference.StartsWith(Prefix, StringComparison.Ordinal) ||
            reference.Length == Prefix.Length || !reference[Prefix.Length..].All(char.IsAsciiDigit))
            return new(AccessOutcome.Invalid);

        try
        {
            // Share the exclusive conversion lock. A competing opener will see the committed draft.
            return await repository.ExecuteQuoteChangeAsync(
                (state, tx) => ExecuteLockedAsync(actor, reference, state, tx, run), token);
        }
        catch (Exception error) when (error is DbException or DataException or TimeoutException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }

    private async Task<AccessResult<T>> ExecuteLockedAsync<T>(AccessActor actor, string reference,
        PublicationState state, IQuoteTransaction tx, Func<IQuoteTransaction, QuoteAccess, VisibleQuote,
        PublicationState, Task<AccessResult<T>>> run) where T : class
    {
        var access = QuoteAccess.Resolve(state.Access, actor, true, AccessPolicy.ApplicationsManage);
        if (access is null)
            return new(AccessOutcome.Forbidden);

        var visible = await QuoteRegister.FetchVisibleAsync(actor, access with { ShowBreakdown = false },
            state, tx, time, applicationReference: reference);
        if (visible is not [var source] || source.Revision.Status != QuoteStatus.Converted ||
            source.Revision.ApplicationReference != reference ||
            source.Saved.Quote.FirstCustomerReference is null)
            return new(AccessOutcome.Missing);

        return await run(tx, access, source, state);
    }

    private async Task<AccessResult<ApplicationSummary>> OpenLockedAsync(string reference, IQuoteTransaction tx,
        QuoteAccess access, VisibleQuote source, CancellationToken token)
    {
        var row = source.Saved.Quote;
        var first = row.FirstCustomerReference!;
        var draft = await tx.FetchApplicationDraftAsync(row.QuoteId);
        DateTimeOffset expiresAt;
        if (draft is null)
        {
            var catalog = await tx.FetchQuestionnairePublicationsAsync();
            if (SelectQuestionnaire(catalog, row.ProductVersionId) is not Guid questionnaire)
                return new(AccessOutcome.Conflict);

            token.ThrowIfCancellationRequested();
            expiresAt = settings.CalculateExpiry(time.GetUtcNow());
            await tx.SaveApplicationDraftAsync(row.QuoteId, reference, questionnaire, expiresAt, access.Username);
        }
        else
        {
            if (draft.ApplicationReference != reference || draft.QuoteId != row.QuoteId)
                return new(AccessOutcome.Missing);

            // Resuming never extends validity, reselects a form or reprices the converted terms.
            expiresAt = draft.ExpiresAt;
        }

        string[] customers = row.SecondCustomerReference is { } second ? [first, second] : [first];
        return new(AccessOutcome.Allowed, new(reference, row.Reference, expiresAt, row.ProposedStartDate,
            row.TermYears, source.Revision.Input.LifeCoverGbp, row.AnnualGbp, row.Frequency, customers));
    }

    private static Guid? SelectQuestionnaire(QuestionnairePublicationState state, Guid productId)
    {
        const string published = "Published";
        // Several published rule sets can share a questionnaire. Pin only the form until submission.
        var ids = from publication in state.Rows
                  where publication.Status == published
                  join form in state.Questionnaires on publication.QuestionnaireVersionId equals form.QuestionnaireVersionId
                  where form.ProductVersionId == productId
                  join rule in state.Rules on publication.RuleVersionId equals rule.RuleVersionId
                  where rule.QuestionnaireVersionId == form.QuestionnaireVersionId
                  select form.QuestionnaireVersionId;
        return ids.Distinct().ToArray() is [var id] && id != Guid.Empty ? id : null;
    }
}
