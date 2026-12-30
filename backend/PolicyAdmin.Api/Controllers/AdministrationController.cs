using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin")]
public sealed class AdministrationController(IAdministrationService service) : ControllerBase
{
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken token) =>
        Respond(await service.UsersAsync(Actor, token));

    [HttpGet("roles")]
    public async Task<IActionResult> Roles(CancellationToken token) =>
        Respond(await service.RolesAsync(Actor, token));

    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole(RoleChange change, CancellationToken token) =>
        Respond(await service.CreateRoleAsync(Actor, change, token));

    [HttpPut("roles")]
    public async Task<IActionResult> UpdateRole(RoleChange change, CancellationToken token) =>
        Respond(await service.UpdateRoleAsync(Actor, change, token));

    [HttpPut("users")]
    public async Task<IActionResult> UpdateUser(Assignment change, CancellationToken token) =>
        Respond(await service.UpdateUserAsync(Actor, change, token));

    private IActionResult Respond<T>(AccessResult<T> result) where T : class =>
        result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);

    private IActionResult Respond(AccessOutcome outcome) => outcome switch
    {
        AccessOutcome.Allowed => NoContent(),
        AccessOutcome.Invalid => BadRequest(),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Conflict => Conflict(),
        AccessOutcome.Unavailable => StatusCode(StatusCodes.Status503ServiceUnavailable),
        _ => Forbid()
    };
}
