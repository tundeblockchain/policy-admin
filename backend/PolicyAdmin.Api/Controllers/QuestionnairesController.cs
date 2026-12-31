using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.Api.Controllers;

[Authorize]
[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/questionnaires/{productVersionId:guid}")]
public sealed class QuestionnairesController(IQuestionnaireCatalogService service) : ControllerBase
{
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<ActionResult<QuestionnaireCatalog>> FetchCatalog(Guid productVersionId, CancellationToken token) =>
        Respond(await service.FetchCatalogAsync(Actor, productVersionId, token));

    [HttpPost]
    public async Task<ActionResult<QuestionnaireCatalog>> CreateQuestionnaire(Guid productVersionId,
        QuestionnaireInput input, CancellationToken token) =>
        Respond(await service.CreateQuestionnaireAsync(Actor, productVersionId, input, token));

    [HttpPost("rules")]
    public async Task<ActionResult<QuestionnaireCatalog>> CreateRules(Guid productVersionId,
        RulesInput input, CancellationToken token) =>
        Respond(await service.CreateRulesAsync(Actor, productVersionId, input, token));

    [HttpPost("simulations")]
    public async Task<ActionResult<QuestionnaireCatalog>> SimulateUnderwriting(Guid productVersionId,
        SimulationInput input, CancellationToken token) =>
        Respond(await service.SimulateUnderwritingAsync(Actor, productVersionId, input, token));

    [HttpPost("preview")]
    public async Task<ActionResult<QuestionnairePreview>> PreviewQuestionnaire(Guid productVersionId,
        PreviewInput input, CancellationToken token) =>
        Respond(await service.PreviewQuestionnaireAsync(Actor, productVersionId, input, token));

    private ActionResult<T> Respond<T>(AccessResult<T> result) where T : class => result.Outcome switch
    {
        AccessOutcome.Allowed => Ok(result.Data),
        AccessOutcome.Invalid => BadRequest(),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => Forbid()
    };
}
