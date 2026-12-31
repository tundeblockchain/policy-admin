using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Rates;

namespace PolicyAdmin.Api.Controllers;

public sealed record RateImportForm(IFormFile File, Guid ProductVersionId, DateOnly EffectiveFrom, DateOnly? EffectiveTo);

[Authorize]
[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/rate-imports")]
public sealed class RateImportsController(IRateDraftService service) : ControllerBase
{
    // Allow 64 MiB of CSV plus 1 MiB of multipart framing.
    private const int MaxRequestBytes = 65 * 1024 * 1024;
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<IActionResult> FetchRateVersions(CancellationToken token) =>
        Respond(await service.FetchRateVersionsAsync(Actor, token));

    [HttpPost("preview")]
    [RequestSizeLimit(MaxRequestBytes)]
    [Consumes("multipart/form-data")]
    public Task<IActionResult> PreviewRateImport([FromForm] RateImportForm form, CancellationToken token) =>
        ImportRatesAsync(form, false, token);

    [HttpPost]
    [RequestSizeLimit(MaxRequestBytes)]
    [Consumes("multipart/form-data")]
    public Task<IActionResult> CreateRateDraft([FromForm] RateImportForm form, CancellationToken token) =>
        ImportRatesAsync(form, true, token);

    private async Task<IActionResult> ImportRatesAsync(RateImportForm form, bool saveDraft, CancellationToken token)
    {
        await using var content = form.File.OpenReadStream();
        var upload = new RateUpload(content, Path.GetExtension(form.File.FileName), form.ProductVersionId,
            form.EffectiveFrom, form.EffectiveTo);
        return Respond(await service.ImportRatesAsync(Actor, upload, saveDraft, token));
    }

    private IActionResult Respond<T>(AccessResult<T> result) where T : class => result.Outcome switch
    {
        AccessOutcome.Allowed => Ok(result.Data),
        AccessOutcome.Invalid => BadRequest(),
        AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
        _ => Forbid()
    };
}
