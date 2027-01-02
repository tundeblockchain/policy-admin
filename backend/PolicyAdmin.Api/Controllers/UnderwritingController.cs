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
[Route("api/applications/{reference}/underwriting")]
public sealed class UnderwritingController(IApplicationService applications) : ControllerBase
{
    [HttpPost("~/api/applications/underwriting/queue")]
    public async Task<ActionResult<UnderwritingQueue>> FetchUnderwritingQueue([FromBody] QueueRequest request,
        CancellationToken token)
    {
        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        var result = await applications.FetchUnderwritingQueueAsync(actor, request, token);
        return result.Outcome switch
        {
            AccessOutcome.Allowed => Ok(result.Data),
            AccessOutcome.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest, title: "Check the page number."),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }

    [HttpPost("{operation}")]
    public async Task<ActionResult<UnderwritingSummary>> ProcessUnderwriting(string reference, string operation,
        [FromBody] UnderwritingRequest request, CancellationToken token)
    {
        // Persisted states such as PendingDecision are never caller-selectable actions.
        UnderwritingOperation? action = operation switch
        {
            "fetch" => UnderwritingOperation.Fetch,
            "claim" => UnderwritingOperation.Claim,
            "request" => UnderwritingOperation.Request,
            "receive" => UnderwritingOperation.Receive,
            "decide" => UnderwritingOperation.Decide,
            "offer" => UnderwritingOperation.Offer,
            "accept" => UnderwritingOperation.Accept,
            "review" => UnderwritingOperation.Review,
            "approve" => UnderwritingOperation.Approve,
            "remind" => UnderwritingOperation.Remind,
            "reassign" => UnderwritingOperation.Reassign,
            "attach" => UnderwritingOperation.Attach,
            "renew" => UnderwritingOperation.Renew,
            _ => null
        };
        if (action is null)
            return NotFound();

        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        var result = await applications.ProcessUnderwritingAsync(actor, reference, action.Value, request, token);
        return result.Outcome switch
        {
            AccessOutcome.Allowed => Ok(result.Data),
            AccessOutcome.Missing => NotFound(),
            AccessOutcome.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "Check the underwriting details, reason and consent."),
            AccessOutcome.Conflict => Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Refresh the application and check pending work or expiry."),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }

    [HttpPost("download")]
    public async Task<IActionResult> DownloadEvidence(string reference, [FromBody] UnderwritingRequest request,
        CancellationToken token)
    {
        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        var result = await applications.DownloadEvidenceAsync(actor, reference, request, token);
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
        return result.Outcome switch
        {
            AccessOutcome.Allowed when result.Data is { } file => File(file.Content, file.MediaType, file.FileName),
            AccessOutcome.Invalid => BadRequest(),
            AccessOutcome.Missing => NotFound(),
            AccessOutcome.Conflict => Conflict(),
            AccessOutcome.Unavailable => StatusCode(StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }
}
