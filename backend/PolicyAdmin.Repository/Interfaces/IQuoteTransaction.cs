using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IQuoteTransaction
{
    Task<CustomerRecord?> FetchCustomerAsync(CustomerFilter scope, string reference);
    Task<SimulationRate[]> FetchRatesAsync(Guid rateVersionId, SimulationKey[] keys);
    Task<long> AllocateQuotationNumberAsync();
    Task SaveQuoteAsync(QuoteRow quote, CoverRow[] covers, BreakdownRow[] benefits);
    Task<StoredQuote[]> FetchQuotesAsync(CustomerFilter scope);
    Task SaveRevisionAsync(Guid quoteId, Guid? parentId, QuoteRelation relation, DateTimeOffset expiresAt, string changedBy);
    Task SaveActionAsync(Guid quoteId, QuoteStatus action, string? applicationReference, string changedBy);
    Task<long> AllocateApplicationNumberAsync();
    Task<ApplicationDraftRow?> FetchApplicationDraftAsync(Guid quoteId);
    Task SaveApplicationDraftAsync(Guid quoteId, string applicationReference, Guid questionnaireVersionId,
        DateTimeOffset expiresAt, string changedBy);
    Task<QuestionnairePublicationState> FetchQuestionnairePublicationsAsync();
    Task<ApplicationRevisionRow[]> FetchApplicationRevisionsAsync(Guid quoteId);
    Task SaveApplicationRevisionAsync(Guid quoteId, int expectedRevision, Guid? submissionId,
        ApplicationLifeRow[] lives, string changedBy);
    Task<UnderwritingActionRow[]> FetchUnderwritingActionsAsync(Guid quoteId);
    Task<byte[]?> FetchEvidenceContentAsync(Guid quoteId, int revision);
    Task SaveUnderwritingActionAsync(Guid quoteId, int expectedRevision, UnderwritingActionRow action);
}
