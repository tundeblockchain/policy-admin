using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/approvals")]
public sealed class ApprovalsController(IApprovalService service) : ControllerBase
{
    internal const string MaximumHeader = "Approval-Maximum-GBP";
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken token)
    {
        var result = await service.ListAsync(Actor, token);
        if (result.Outcome != AccessOutcome.Allowed)
            return Respond(result.Outcome);

        Response.Headers[MaximumHeader] = service.MaximumAmount.ToString("F2", CultureInfo.InvariantCulture);
        return Ok(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Submit(ApprovalInput input, CancellationToken token) =>
        Respond(await service.SubmitAsync(Actor, input, token));

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, ApprovalChange change, CancellationToken token) =>
        Respond(await service.ChangeAsync(Actor, id, ApprovalAction.Approve, change, token));

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, ApprovalChange change, CancellationToken token) =>
        Respond(await service.ChangeAsync(Actor, id, ApprovalAction.Reject, change, token));

    [HttpPost("{id:guid}/refer")]
    public async Task<IActionResult> Refer(Guid id, ApprovalChange change, CancellationToken token) =>
        Respond(await service.ChangeAsync(Actor, id, ApprovalAction.Refer, change, token));

    [HttpPost("{id:guid}/withdraw")]
    public async Task<IActionResult> Withdraw(Guid id, ApprovalChange change, CancellationToken token) =>
        Respond(await service.ChangeAsync(Actor, id, ApprovalAction.Withdraw, change, token));

    [HttpPost("{id:guid}/resubmit")]
    public async Task<IActionResult> Resubmit(Guid id, ApprovalChange change, CancellationToken token) =>
        Respond(await service.ChangeAsync(Actor, id, ApprovalAction.Resubmit, change, token));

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
