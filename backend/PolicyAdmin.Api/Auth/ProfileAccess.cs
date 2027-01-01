using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using PolicyAdmin.Api.Controllers;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service;
using PolicyAdmin.Service.Quotations;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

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
        builder.Services.AddControllers().AddApplicationPart(typeof(ProfileController).Assembly)
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter<AddressUse>());
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter<AddressSource>());
            });
        builder.Services.AddPolicyAdminServices();
        var quotes = builder.Configuration.GetSection("Quotes").Get<QuoteSettings>() ?? new();
        quotes.Validate(TimeProvider.System.GetUtcNow());
        builder.Services.AddSingleton(quotes);
        var applications = builder.Configuration.GetSection("Applications").Get<ApplicationSettings>() ?? new();
        applications.Validate(TimeProvider.System.GetUtcNow());
        builder.Services.AddSingleton(applications);
        var matching = builder.Configuration.GetSection("CustomerMatching").Get<CustomerMatching>() ?? new();
        matching.Validate();
        builder.Services.AddSingleton(matching);
        var approvals = new DemoApprovals();
        if (identity.Emulated && builder.Configuration.GetSection("DemoApprovals").Exists())
        {
            builder.Configuration.GetSection("DemoApprovals").Bind(approvals);
            approvals.Validate();
        }
        builder.Services.AddSingleton(approvals);
        builder.Services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
        // Same-origin clients need no CORS grants. Never allow an implicit wildcard.
        var origins = builder.Configuration.GetSection("Frontend:Origins").Get<string[]>() ?? [];
        if (origins.Contains("*"))
            throw new InvalidOperationException("Configure explicit frontend origins.");
        builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
            policy.WithOrigins(origins).WithMethods("GET", "POST", "PUT").WithHeaders("Authorization", "Content-Type")
                .WithExposedHeaders(ApprovalsController.MaximumHeader, "Content-Location")));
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
        app.MapControllers();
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

        var service = context.RequestServices.GetRequiredService<IProfileService>();
        var (profile, unavailable) = await service.ResolveAsync(subject, context.RequestAborted);
        if (profile is null)
        {
            context.Response.StatusCode = unavailable
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status403Forbidden;
            return;
        }

        context.Features.Set(profile);
        context.Features.Set(new AccessActor(subject, profile));
        await next(context);
    }
}
