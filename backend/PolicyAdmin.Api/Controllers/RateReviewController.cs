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
[Route("api/publications/{id:guid}/rates")]
public sealed class RateReviewController(IRateReviewService service) : ControllerBase
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 50;
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<ActionResult<RateReviewPage>> FetchRatePage(Guid id, [FromQuery] PublicationRateFilter filter,
        CancellationToken token, [FromQuery] int page = DefaultPage, [FromQuery] int pageSize = DefaultPageSize)
    {
        var result = await service.FetchRatePageAsync(Actor, id, filter, page, pageSize, token);
        if (result.Data is null)
            return Failure(result.Outcome);

        return Ok(result.Data);
    }

    [HttpGet("export")]
    [Produces("text/csv", "application/problem+json")]
    public async Task<IActionResult> ExportRates(Guid id, [FromQuery] PublicationRateFilter filter,
        [FromQuery] Guid? expectedPreviousRateVersionId, CancellationToken token)
    {
        var result = await service.ExportRatesAsync(Actor, id, filter, token, expectedPreviousRateVersionId);
        if (result.Data is null)
            return Failure(result.Outcome);

        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers.ContentDisposition = $"attachment; filename=\"rate-review-{id:D}.csv\"";
        try
        {
            await RateReviewCsv.WriteAsync(Response.Body, result.Data, token);
            return new EmptyResult();
        }
        catch
        {
            // Never terminate an incomplete stream with a successful final HTTP chunk.
            HttpContext.Abort();
            throw;
        }
    }

    private ActionResult Failure(AccessOutcome outcome) => outcome switch
    {
        AccessOutcome.Invalid => BadRequest(),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Conflict => Conflict(),
        AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => Forbid()
    };
}
