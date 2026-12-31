using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;

namespace PolicyAdmin.Api.Controllers;

[Authorize]
[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/customers/{reference}/personal-relationships")]
public sealed class PersonalRelationshipsController(IPersonalRelationshipService service) : ControllerBase
{
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<IActionResult> FetchPersonalRelationships(string reference, CancellationToken token)
    {
        var result = await service.FetchPersonalRelationshipsAsync(Actor, reference, token);
        if (result.Outcome == AccessOutcome.Allowed)
            return Ok(result.Data);

        return Respond(result.Outcome);
    }

    [HttpPost]
    public async Task<IActionResult> AddPersonalRelationship(string reference, PersonalRelationshipInput input,
        CancellationToken token) =>
        Respond(await service.SavePersonalRelationshipAsync(Actor, reference, null, input, token));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> AmendPersonalRelationship(string reference, Guid id,
        PersonalRelationshipInput input, CancellationToken token) =>
        Respond(await service.SavePersonalRelationshipAsync(Actor, reference, id, input, token));

    private IActionResult Respond(AccessOutcome outcome) => outcome switch
    {
        AccessOutcome.Allowed => NoContent(),
        AccessOutcome.Invalid => BadRequest(),
        AccessOutcome.Missing => NotFound(),
        AccessOutcome.Conflict => Conflict(),
        _ => Forbid()
    };
}
