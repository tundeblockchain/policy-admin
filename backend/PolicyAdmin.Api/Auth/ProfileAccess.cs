using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;

namespace PolicyAdmin.Api.Auth;

public static class ProfileAccess
{
    public static void AddProfileAccess(this WebApplicationBuilder builder)
    {
        var identity = FirebaseIdentity.From(builder);
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(identity.Configure);
        builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(
            new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        builder.Services.AddScoped<IProfileRepository, ProfileRepository>();
        builder.Services.AddScoped<ProfileService>();
        builder.Services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
        // Same-origin clients need no CORS grants. Never allow an implicit wildcard.
        var origins = builder.Configuration.GetSection("Frontend:Origins").Get<string[]>() ?? [];
        if (origins.Contains("*"))
            throw new InvalidOperationException("Configure explicit frontend origins.");
        builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
            policy.WithOrigins(origins).WithMethods("GET", "POST", "PUT").WithHeaders("Authorization", "Content-Type")));
    }

    public static void MapProfileAccess(this WebApplication app)
    {
        app.UseCors();
        app.UseStatusCodePages();
        app.Use(async (context, next) =>
        {
            if (context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is null)
                context.Response.Headers.CacheControl = "no-store";
            await next(context);
        });
        app.UseAuthentication();
        app.UseAuthorization();
        app.Use(ResolveProfile);
        app.MapGet("/api/me", (HttpContext context) => context.Features.GetRequiredFeature<AccessProfile>())
            .RequireAuthorization()
            .Produces<AccessProfile>()
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(503);
    }

    private static async Task ResolveProfile(HttpContext context, RequestDelegate next)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint is null || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await next(context);
            return;
        }

        var subject = context.User.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(subject))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var service = context.RequestServices.GetRequiredService<ProfileService>();
        var (profile, unavailable) = await service.ResolveAsync(subject, context.RequestAborted);
        if (profile is null)
        {
            context.Response.StatusCode = unavailable
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status403Forbidden;
            return;
        }

        context.Features.Set(profile);
        await next(context);
    }
}
