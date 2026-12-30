using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Route("health")]
[AllowAnonymous]
[ResponseCache(NoStore = true)]
public sealed class HealthController : ControllerBase
{
    [HttpGet("live")]
    public IActionResult Live() => Ok();

    [HttpGet("ready")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Ready([FromServices] IReadinessService readiness, CancellationToken cancellation)
    {
        if (await readiness.IsReadyAsync(cancellation))
            return Ok();

        return Problem(
            title: "Service unavailable",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
