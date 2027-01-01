using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/applications")]
public sealed class ApplicationsController(IApplicationService service) : ControllerBase
{
    [HttpPost("{reference}/disclosures/{operation}")]
    public async Task<ActionResult<DisclosureSummary>> ProcessDisclosure(string reference, string operation,
        [FromBody] DisclosureRequest request, CancellationToken token)
    {
        // Restrict routes to wire names. Numeric enum values must never select a write.
        DisclosureOperation? action = operation switch
        {
            "fetch" => DisclosureOperation.Fetch,
            "preview" => DisclosureOperation.Preview,
            "save" => DisclosureOperation.Save,
            "submit" => DisclosureOperation.Submit,
            _ => null
        };
        if (action is null)
            return NotFound();

        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        var result = await service.ProcessDisclosureAsync(actor, reference, action.Value, request, token);
        return result.Outcome switch
        {
            AccessOutcome.Allowed => Ok(result.Data),
            AccessOutcome.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "Check the answers, declarations and consent for each life."),
            AccessOutcome.Missing => NotFound(),
            AccessOutcome.Conflict => Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Check application validity, revision and published rules before retrying."),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }

    [HttpPost("{reference}/open")]
    public async Task<ActionResult<ApplicationSummary>> OpenApplication(string reference, CancellationToken token)
    {
        // Only the public handoff reference is accepted. The server restores the quote and customer scope.
        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        var result = await service.OpenApplicationAsync(actor, reference, token);
        return result.Outcome switch
        {
            AccessOutcome.Allowed => Ok(result.Data),
            AccessOutcome.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid application reference"),
            AccessOutcome.Missing => NotFound(),
            AccessOutcome.Conflict => Problem(statusCode: StatusCodes.Status409Conflict,
                title: "A unique published questionnaire is required for this product."),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }
}
