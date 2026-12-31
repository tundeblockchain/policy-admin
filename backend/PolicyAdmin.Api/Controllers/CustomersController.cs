using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Api.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/customers")]
public sealed class CustomersController(ICustomerService service) : ControllerBase
{
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? search, CancellationToken token)
    {
        var result = await service.SearchAsync(Actor, search, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);
    }

    [HttpPost("matches")]
    public async Task<IActionResult> FindMatchingCustomers(CustomerMatch request, CancellationToken token)
    {
        var result = await service.FindMatchingCustomersAsync(Actor, request, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);
    }

    [HttpGet("{reference}")]
    public async Task<IActionResult> Fetch(string reference, CancellationToken token)
    {
        var result = await service.FetchAsync(Actor, reference, token);
        if (result.Data is { } record && record.Reference != reference)
            Response.Headers.ContentLocation = $"/api/customers/{record.Reference}";
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);
    }

    [HttpGet("{reference}/relationships")]
    public async Task<IActionResult> FetchRelationships(string reference, CancellationToken token)
    {
        var result = await service.FetchRelationshipsAsync(Actor, reference, token);
        return result.Outcome == AccessOutcome.Allowed ? Ok(result.Data) : Respond(result.Outcome);
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegistrationRequest request, CancellationToken token)
    {
        var result = await service.RegisterAsync(Actor, request, token);
        if (result.Outcome != AccessOutcome.Allowed)
            return Respond(result.Outcome);

        return CreatedAtAction(nameof(Fetch), new { reference = result.Data!.Reference }, result.Data);
    }

    [HttpPost("{reference}/addresses")]
    public async Task<IActionResult> ChangeAddress(string reference, AddressRequest request, CancellationToken token) =>
        Respond(await service.ChangeAddressAsync(Actor, reference, request, token));

    private IActionResult Respond(AccessOutcome outcome) => outcome switch
    {
        AccessOutcome.Allowed => NoContent(),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Conflict => Conflict(),
        AccessOutcome.Invalid => BadRequest(),
        _ => Forbid()
    };
}
