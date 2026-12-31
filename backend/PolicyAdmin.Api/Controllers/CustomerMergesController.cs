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
    public async Task<IActionResult> CompareCustomers([FromQuery] string survivor, [FromQuery] string duplicate,
        CancellationToken token)
    {
        var result = await service.CompareCustomersAsync(Actor, survivor, duplicate, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);
    }

    [HttpGet]
    public async Task<IActionResult> FetchPendingMerges(CancellationToken token)
    {
        var result = await service.FetchPendingMergesAsync(Actor, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);
    }

    [HttpPost]
    public async Task<IActionResult> ProposeMerge(MergeProposal proposal, CancellationToken token) =>
        Respond(await service.ProposeMergeAsync(Actor, proposal, token));

    [HttpPost("{id:long}/approve")]
    public async Task<IActionResult> ApproveMerge(long id, MergeDecision decision, CancellationToken token) =>
        Respond(await service.RecordMergeDecisionAsync(Actor, id, decision, true, token));

    [HttpPost("{id:long}/reject")]
    public async Task<IActionResult> RejectMerge(long id, MergeDecision decision, CancellationToken token) =>
        Respond(await service.RecordMergeDecisionAsync(Actor, id, decision, false, token));

    private IActionResult Respond(AccessOutcome outcome) => outcome switch
    {
        AccessOutcome.Allowed => NoContent(),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Conflict => Conflict(),
        AccessOutcome.Invalid => BadRequest(),
        _ => Forbid()
    };
}
