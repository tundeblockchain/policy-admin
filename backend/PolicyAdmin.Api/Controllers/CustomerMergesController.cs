using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/customers/merges")]
public sealed class CustomerMergesController(ICustomerMergeService service) : ControllerBase
{
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet("compare")]
    public async Task<IActionResult> Compare([FromQuery] string survivor, [FromQuery] string duplicate,
        CancellationToken token)
    {
        var result = await service.CompareAsync(Actor, survivor, duplicate, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);
    }

    [HttpGet]
    public async Task<IActionResult> Pending(CancellationToken token)
    {
        var result = await service.PendingAsync(Actor, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);
    }

    [HttpPost]
    public async Task<IActionResult> Propose(MergeProposal proposal, CancellationToken token) =>
        Respond(await service.ProposeAsync(Actor, proposal, token));

    [HttpPost("{id:long}/approve")]
    public async Task<IActionResult> Approve(long id, MergeDecision decision, CancellationToken token) =>
        Respond(await service.DecideAsync(Actor, id, decision, true, token));

    [HttpPost("{id:long}/reject")]
    public async Task<IActionResult> Reject(long id, MergeDecision decision, CancellationToken token) =>
        Respond(await service.DecideAsync(Actor, id, decision, false, token));

    private IActionResult Respond(AccessOutcome outcome) => outcome switch
    {
        AccessOutcome.Allowed => NoContent(),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Conflict => Conflict(),
        AccessOutcome.Invalid => BadRequest(),
        _ => Forbid()
    };
}
