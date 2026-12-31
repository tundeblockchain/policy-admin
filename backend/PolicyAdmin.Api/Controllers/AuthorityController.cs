using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/admin/authority")]
public sealed class AuthorityController(IAuthorityService service) : ControllerBase
{
    public sealed record Change(string Uid, decimal? Underwriting, decimal? Claims, long? Revision);
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken token)
    {
        var result = await service.ListAsync(Actor, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Forbid();
    }

    [HttpPut]
    public async Task<IActionResult> Save(Change change, CancellationToken token)
    {
        if (change is not { Underwriting: decimal underwriting, Claims: decimal claims, Revision: long revision })
            return BadRequest();

        var limit = new AuthorityLimit(change.Uid, underwriting, claims, revision);
        return await service.SaveAsync(Actor, limit, token) switch
        {
            AccessOutcome.Allowed => NoContent(),
            AccessOutcome.Invalid => BadRequest(),
            AccessOutcome.Conflict => Conflict(),
            AccessOutcome.Missing => NotFound(),
            _ => Forbid()
        };
    }
}
