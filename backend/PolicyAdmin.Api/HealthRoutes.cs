namespace PolicyAdmin.Api;

internal static class HealthRoutes
{
    public static void MapHealthRoutes(this WebApplication app)
    {
        var health = app.MapGroup("/health").AllowAnonymous().WithTags("Health");
        health.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });

        health.MapGet("/live", () => Results.Ok())
            .WithSummary("Check that the API responds independently of PostgreSQL.")
            .Produces(StatusCodes.Status200OK);

        health.MapGet("/ready", Ready)
            .WithSummary("Check access to the migrated profile routine.")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> Ready(
        HttpContext context, ReadinessService readiness, CancellationToken cancellationToken)
    {
        if (await readiness.IsReadyAsync(cancellationToken))
            return Results.Ok();

        return Results.Problem(
            title: "Service unavailable",
            statusCode: StatusCodes.Status503ServiceUnavailable,
            extensions: new Dictionary<string, object?> { ["traceId"] = context.TraceIdentifier });
    }
}
