using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Simulations;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/formulas")]
public sealed class FormulasController(IFormulaService formulas) : ControllerBase
{
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet("defaults")]
    public async Task<ActionResult<FormulaRequest>> FetchDefaults(Guid productVersionId, CancellationToken token) =>
        Respond(await formulas.FetchDefaultsAsync(Actor, productVersionId, token));

    [HttpGet]
    public async Task<ActionResult<FormulaVersion[]>> FetchFormulas(Guid productVersionId, CancellationToken token) =>
        Respond(await formulas.FetchFormulasAsync(Actor, productVersionId, token));

    [HttpPost]
    public async Task<ActionResult<FormulaVersion>> CreateFormula(FormulaRequest input, CancellationToken token) =>
        Respond(await formulas.CreateFormulaAsync(Actor, input, token), created: true);

    [HttpGet("simulations")]
    public async Task<ActionResult<SimulationHeader[]>> FetchBatches(Guid productVersionId, CancellationToken token) =>
        Respond(await formulas.FetchBatchesAsync(Actor, productVersionId, token));

    [HttpPost("simulations")]
    public async Task<ActionResult<SimulationDetail>> SimulatePremiums(SimulationRequest input, CancellationToken token) =>
        Respond(await formulas.SimulatePremiumsAsync(Actor, input, token), created: true);

    [HttpGet("simulations/{batchId:guid}")]
    public async Task<ActionResult<SimulationDetail>> FetchSimulation(Guid productVersionId, Guid batchId,
        CancellationToken token) =>
        Respond(await formulas.FetchSimulationAsync(Actor, productVersionId, batchId, token));

    private ActionResult Respond<T>(AccessResult<T> result, bool created = false) where T : class =>
        result.Outcome switch
        {
            AccessOutcome.Allowed => created ? StatusCode(StatusCodes.Status201Created, result.Data) : Ok(result.Data),
            AccessOutcome.Missing => NotFound(),
            AccessOutcome.Invalid => BadRequest(),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
}
