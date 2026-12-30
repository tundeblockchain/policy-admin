using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
public sealed class ProfileController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public AccessProfile Me() => HttpContext.Features.GetRequiredFeature<AccessProfile>();
}
