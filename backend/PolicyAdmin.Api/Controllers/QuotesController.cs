using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Quotations;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/quotes")]
public sealed class QuotesController(IQuoteService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<QuoteRevision[]>> FetchQuotes([FromQuery] string[]? references,
        [FromQuery] string? customerReference, CancellationToken token)
    {
        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        // A supplied but empty selection must not fall back to returning the entire register.
        var selection = Request.Query.ContainsKey("references") ? references ?? [] : null;
        if (Request.Query.ContainsKey("customerReference") && string.IsNullOrWhiteSpace(customerReference))
            return BadRequest(new { Failure = "InvalidSelection" });

        var result = await service.FetchQuotesAsync(actor, selection, token, customerReference);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : HistoryFailure(result);
    }

    [HttpPost("{reference}/revise")]
    public Task<ActionResult<QuoteRevision>> ReviseQuote(string reference, QuoteRequest request, CancellationToken token) =>
        ChangeQuoteAsync(reference, QuoteCommand.Revise, request, token);

    [HttpPost("{reference}/{operation}")]
    public async Task<ActionResult<QuoteRevision>> ApplyQuoteAction(string reference, string operation, CancellationToken token)
    {
        // Reject integers, comma-separated combinations and unrecognised route names.
        if (!Enum.TryParse<QuoteCommand>(operation, true, out var command) ||
            !Enum.IsDefined(command) || operation != command.ToString().ToLowerInvariant())
            return BadRequest(new { Failure = "InvalidAction" });

        return await ChangeQuoteAsync(reference, command, null, token);
    }

    private async Task<ActionResult<QuoteRevision>> ChangeQuoteAsync(string reference, QuoteCommand operation,
        QuoteRequest? request, CancellationToken token)
    {
        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        var result = await service.ChangeQuoteAsync(actor, reference, operation, request, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data!.Single()) : HistoryFailure(result);
    }

    private ActionResult HistoryFailure(QuoteHistoryResult result) => result.Outcome switch
    {
        AccessOutcome.Invalid => BadRequest(new { result.Failure, result.EligibilityMessage }),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => Forbid()
    };

    [HttpPost]
    public async Task<ActionResult<QuoteResponse>> CalculateQuote(QuoteRequest request, CancellationToken token)
    {
        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        var result = await service.CalculateQuoteAsync(actor, request, token);
        return result.Outcome switch
        {
            AccessOutcome.Allowed => Ok(result.Data),
            AccessOutcome.Invalid => BadRequest(new { result.Failure, result.EligibilityMessage }),
            AccessOutcome.Missing => NotFound(),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }
}
