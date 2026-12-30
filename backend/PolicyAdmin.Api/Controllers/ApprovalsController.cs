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
    public async Task<IActionResult> Approve(Guid id, CancellationToken token) =>
        Respond(await service.ReviewAsync(Actor, id, token));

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
