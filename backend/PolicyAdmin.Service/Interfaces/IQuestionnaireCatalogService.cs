using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.Service.Interfaces;

public interface IQuestionnaireCatalogService
{
    Task<AccessResult<QuestionnaireCatalog>> FetchCatalogAsync(AccessActor actor, Guid product, CancellationToken token);
    Task<AccessResult<QuestionnaireCatalog>> CreateQuestionnaireAsync(AccessActor actor, Guid product,
        QuestionnaireInput input, CancellationToken token);
    Task<AccessResult<QuestionnaireCatalog>> CreateRulesAsync(AccessActor actor, Guid product,
        RulesInput input, CancellationToken token);
    Task<AccessResult<QuestionnairePreview>> PreviewQuestionnaireAsync(AccessActor actor, Guid product,
        PreviewInput input, CancellationToken token);
    Task<AccessResult<QuestionnaireCatalog>> SimulateUnderwritingAsync(AccessActor actor, Guid product,
        SimulationInput input, CancellationToken token);
}
