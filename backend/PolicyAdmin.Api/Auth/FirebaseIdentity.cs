using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace PolicyAdmin.Api.Auth;

internal sealed record FirebaseIdentity(string? Project, bool Emulated)
{
    public static FirebaseIdentity From(WebApplicationBuilder builder)
    {
        var host = builder.Configuration["FIREBASE_AUTH_EMULATOR_HOST"];
        var project = builder.Configuration["Firebase:ProjectId"];
        if (string.IsNullOrEmpty(host))
            return new(project, false);

        if (!(builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Test")) ||
            host != "127.0.0.1:9099" || project is not (null or "demo-policy-admin"))
            throw new InvalidOperationException("Firebase emulator requires the local demo project and environment.");

        return new("demo-policy-admin", true);
    }

    public void Configure(JwtBearerOptions options)
    {
        var issuer = $"https://securetoken.google.com/{Project}";
        if (!Emulated && !string.IsNullOrWhiteSpace(Project))
            options.Authority = issuer;

        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = issuer,
            ValidAudience = Project,
            IgnoreTrailingSlashWhenValidatingAudience = false,
            ValidateIssuerSigningKey = !Emulated,
            RequireSignedTokens = !Emulated,
            ValidAlgorithms = [Emulated ? SecurityAlgorithms.None : SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.Zero
        };
        options.Events.OnMessageReceived = context =>
        {
            var remote = context.HttpContext.Connection.RemoteIpAddress;
            if (string.IsNullOrWhiteSpace(Project) ||
                (Emulated && remote is not null && !System.Net.IPAddress.IsLoopback(remote)))
                context.NoResult();
            return Task.CompletedTask;
        };
        options.Events.OnTokenValidated = ValidateIdentity;
    }

    private Task ValidateIdentity(TokenValidatedContext context)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (context.SecurityToken is not JsonWebToken token ||
            string.IsNullOrWhiteSpace(token.Subject) || token.Subject.Length > 128 ||
            !token.Audiences.SequenceEqual([Project]) ||
            !token.TryGetPayloadValue<long>("iat", out var issued) || issued <= 0 || issued > now ||
            !token.TryGetPayloadValue<long>("auth_time", out var time) || time <= 0 || time > now ||
            (Emulated ? token.Alg != SecurityAlgorithms.None : string.IsNullOrWhiteSpace(token.Kid)))
        {
            context.Fail("Invalid Firebase identity.");
            return Task.CompletedTask;
        }

        // Only the verified UID crosses the trust boundary. Never import token roles or scope.
        var identity = new ClaimsIdentity([new Claim("sub", token.Subject)], JwtBearerDefaults.AuthenticationScheme);
        context.Principal = new ClaimsPrincipal(identity);
        return Task.CompletedTask;
    }
}
