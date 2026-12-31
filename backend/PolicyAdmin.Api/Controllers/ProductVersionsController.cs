using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Products;

namespace PolicyAdmin.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/product-versions")]
public sealed class ProductVersionsController(IProductVersionService service) : ControllerBase
{
    private AccessActor Actor => HttpContext.Features.GetRequiredFeature<AccessActor>();

    [HttpGet]
    public async Task<ActionResult<ProductCatalog>> FetchProductVersions(CancellationToken token)
    {
        var result = await service.FetchProductVersionsAsync(Actor, token);
        return result.Outcome switch
        {
            AccessOutcome.Allowed => Ok(result.Data),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }

    [HttpPost]
    public async Task<ActionResult<ProductVersion>> CreateProductDraft(ProductDraft draft, CancellationToken token)
    {
        var result = await service.CreateProductDraftAsync(Actor, draft, token);
        return result.Outcome switch
        {
            AccessOutcome.Allowed => StatusCode(StatusCodes.Status201Created, result.Data),
            AccessOutcome.Invalid => Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "Check product dates, eligibility and benefit limits, rate precision and cover bands."),
            AccessOutcome.Unavailable => Problem(statusCode: StatusCodes.Status503ServiceUnavailable),
            _ => Forbid()
        };
    }
}
