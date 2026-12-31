using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IQuestionnairePublicationRepository
{
    Task<QuestionnairePublicationState> FetchPublicationsAsync(CancellationToken token);
    Task<AccessOutcome> ChangePublicationAsync(
        Func<QuestionnairePublicationState, QuestionnairePublicationDecision> decide, CancellationToken token);
}
