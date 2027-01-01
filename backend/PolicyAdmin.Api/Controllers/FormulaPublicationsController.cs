using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Publications;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/formula-publications")]
public sealed class FormulaPublicationsController(IFormulaPublicationService publications) : ControllerBase
{
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<ActionResult<FormulaPublicationItem[]>> FetchPublications(CancellationToken token)
    {
        var result = await publications.FetchPublicationsAsync(Actor, token);
        if (result.Outcome != AccessOutcome.Allowed)
            return Respond(result.Outcome);

        return Ok(result.Data);
    }

    [HttpGet("evidence")]
    public async Task<ActionResult<Guid[]>> FetchSimulationEvidence(CancellationToken token)
    {
        var result = await publications.FetchSimulationEvidenceAsync(Actor, token);
        if (result.Outcome != AccessOutcome.Allowed)
            return Respond(result.Outcome);

        return Ok(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> SubmitPublication(FormulaSubmission submission, CancellationToken token) =>
        Respond(await publications.SubmitPublicationAsync(Actor, submission, token));

    [HttpPost("{id:guid}/{operation}")]
    public async Task<IActionResult> ChangePublication(Guid id, string operation, PublicationChange change,
        CancellationToken token) =>
        Respond(await publications.ChangePublicationAsync(Actor, id, operation, change, token));

    private ActionResult Respond(AccessOutcome outcome) => outcome switch
    {
        AccessOutcome.Allowed => NoContent(),
        AccessOutcome.Invalid => BadRequest(),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Conflict => Conflict(),
        AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => Forbid()
    };
}
