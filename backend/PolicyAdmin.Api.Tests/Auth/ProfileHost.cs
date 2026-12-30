using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PolicyAdmin.Api.Auth;

namespace PolicyAdmin.Api.Tests.Auth;

internal sealed class ProfileHost : WebApplicationFactory<Program>, IProfileRepository
{
    public const string Demo = "demo-policy-admin";
    public List<string> Lookups { get; } = [];
    public AccessProfile? Profile { get; set; }
    public bool Outage { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
        builder.UseSetting("FIREBASE_AUTH_EMULATOR_HOST", "127.0.0.1:9099");
        builder.UseSetting("Firebase:ProjectId", Demo);
        builder.ConfigureTestServices(services => services.AddSingleton<IProfileRepository>(this));
    }

    public Task<AccessProfile?> FindAsync(string subject, CancellationToken cancellation)
    {
        Lookups.Add(subject);
        if (Outage)
            throw new TimeoutException("private information");
        return Task.FromResult(Profile);
    }

    public static AuthenticationHeaderValue Token(
        string uid = "pas-staff", string project = Demo, bool expired = false,
        string? issuer = null, bool future = false)
    {
        var now = DateTime.UtcNow;
        var issued = now.AddMinutes(future ? 1 : -5);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = $"https://securetoken.google.com/{issuer ?? Demo}",
            Audience = project,
            NotBefore = now.AddMinutes(-5),
            IssuedAt = issued,
            Expires = now.AddMinutes(expired ? -1 : 5),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = uid,
                ["role"] = "Admin",
                ["auth_time"] = new DateTimeOffset(issued).ToUnixTimeSeconds()
            }
        });
        return new AuthenticationHeaderValue("Bearer", token);
    }
}
