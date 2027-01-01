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
    [HttpPost]
    public async Task<ActionResult<QuoteResponse>> CalculateQuote(QuoteRequest request, CancellationToken token)
    {
        var actor = HttpContext.Features.GetRequiredFeature<AccessActor>();
        var result = await service.CalculateQuoteAsync(actor, request, token);
        return result.Outcome switch
        {
            AccessOutcome.Allowed => Ok(result.Data),
            AccessOutcome.Invalid => BadRequest(new { result.Failure }),
            AccessOutcome.Missing => NotFound(),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }
}
