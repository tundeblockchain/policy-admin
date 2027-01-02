using System.Data;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Questionnaires;
using PolicyAdmin.Service.Quotations;
using PolicyAdmin.Service.Underwriting;

namespace PolicyAdmin.Service.Applications;

internal sealed class DisclosureWorkflow(IQuestionnaireService engine, TimeProvider time, ApplicationSettings settings)
{
    internal async Task<AccessResult<DisclosureSummary>> ProcessAsync(IQuoteTransaction tx, QuoteAccess access,
        QuoteRow quote, string reference, DisclosureOperation operation, DisclosureRequest request, CancellationToken token)
    {
        var draft = await tx.FetchApplicationDraftAsync(quote.QuoteId);
        if (draft is null || draft.QuoteId != quote.QuoteId || draft.ApplicationReference != reference)
            return new(AccessOutcome.Missing);
        if (operation != DisclosureOperation.Fetch && time.GetUtcNow() >= draft.ExpiresAt)
            return new(AccessOutcome.Conflict);

        var catalog = await tx.FetchQuestionnairePublicationsAsync();
        var form = catalog.Questionnaires.SingleOrDefault(f => f.ProductVersionId == quote.ProductVersionId &&
            f.QuestionnaireVersionId == draft.QuestionnaireVersionId);
        if (form is null || QuestionnaireCatalogService.MapFields(form.ProductVersionId, form.QuestionnaireVersionId,
            form.Fields) is not { } version || engine.ValidateQuestionnaire(version) != null)
            return new(AccessOutcome.Conflict);

        int[] positions = quote.SecondCustomerReference is null ? [(int)LifePosition.First] :
            [(int)LifePosition.First, (int)LifePosition.Second];
        var disclosure = new DisclosureForm(engine, version, form, positions);
        var history = await tx.FetchApplicationRevisionsAsync(quote.QuoteId);
        var current = history.FirstOrDefault();
        var revision = current?.Revision ?? 0;
        // A concurrent acceptance and amendment share the application write lock.
        var accepted = current?.SubmissionId is Guid id && (await tx.FetchUnderwritingActionsAsync(quote.QuoteId))
            .Any(a => a.SubmissionId == id && a.Kind == (int)UnderwritingOperation.Accept);
        if (accepted && operation != DisclosureOperation.Fetch)
            return new(AccessOutcome.Conflict);
        if (operation is DisclosureOperation.Preview or DisclosureOperation.Save &&
            (request.Life is not int position || !positions.Contains(position)))
            return new(AccessOutcome.Invalid);
        if (operation == DisclosureOperation.Fetch)
        {
            // Expiry closes edits without concealing submission history.
            var summary = disclosure.Render(history, access.CanViewMedical, null);
            return new(AccessOutcome.Allowed, accepted || time.GetUtcNow() >= draft.ExpiresAt
                ? summary with { CanSubmit = false, ReadOnly = true } : summary);
        }
        if (operation == DisclosureOperation.Preview)
            return new(AccessOutcome.Allowed, disclosure.Render(history, access.CanViewMedical, request));
        if (request.Revision is null || request.Revision < 0 || !Enum.IsDefined(operation))
            return new(AccessOutcome.Invalid);
        if (request.Revision != revision)
            return new(AccessOutcome.Conflict);

        Guid? submission = null;
        ApplicationLifeRow[] lives;
        if (operation == DisclosureOperation.Save)
        {
            if (disclosure.ReplaceLife(current, request) is not { } edited)
                return new(AccessOutcome.Invalid);
            lives = edited;
        }
        else
        {
            if (current?.SubmissionId is not null)
                return new(AccessOutcome.Conflict);
            if (request.Answers != null || request.Life != null || current is null || !disclosure.CanSubmit(current))
                return new(AccessOutcome.Invalid);

            // Resolve every life against the same publication snapshot, then commit a single submission.
            submission = Guid.NewGuid();
            List<ApplicationLifeRow> assessed = [];
            foreach (var life in current.Lives)
            {
                var assessment = ApplicationAssessment.AssessSubmission(engine, submission.Value, life.Life, form,
                    DisclosureForm.Restore(life), catalog.Rows, catalog.Rules, settings.AutomaticDecline);
                if (assessment is null)
                    return new(AccessOutcome.Conflict);
                assessed.Add(assessment);
            }
            lives = assessed.ToArray();
        }

        token.ThrowIfCancellationRequested();
        if (time.GetUtcNow() >= draft.ExpiresAt)
            return new(AccessOutcome.Conflict);
        await tx.SaveApplicationRevisionAsync(quote.QuoteId, revision, submission, lives, access.Username);
        history = await tx.FetchApplicationRevisionsAsync(quote.QuoteId);
        if (history.Length == 0 || history[0].Revision != revision + 1 || history[0].SubmissionId != submission)
            throw new DataException("Application revision was not recorded.");

        return new(AccessOutcome.Allowed, disclosure.Render(history, access.CanViewMedical, null));
    }
}
