using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Interfaces;

public interface IQuestionnaireRepository
{
    Task<AccessResult<QuestionnaireCatalog>> FetchOrAppendAsync(Guid productVersionId,
        Func<AccessSnapshot, string?> authorize,
        Func<QuestionnaireCatalog, AccessResult<QuestionnaireWrite>>? prepare, CancellationToken token);
}
