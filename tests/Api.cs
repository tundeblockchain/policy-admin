using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace PolicyAdmin.AcceptanceTests;

internal sealed class Api : IDisposable
{
    private readonly Process process;
    public string Url { get; } = $"http://127.0.0.1:{Database.FreePort()}";
    private readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(7) };

    public Api(string connection, bool demo = false, string? approvalMaximum = null, string? origin = null,
        bool? matchPostcode = null)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList = { "PolicyAdmin.Api.dll", "--urls", Url }
        };
        var env = start.Environment;
        env["DOTNET_ENVIRONMENT"] = env["ASPNETCORE_ENVIRONMENT"] = demo ? "Test" : "Production";
        env["ConnectionStrings__PolicyAdmin"] = connection;
        env.Remove("FIREBASE_AUTH_EMULATOR_HOST");
        if (demo)
        {
            if (matchPostcode is not null)
                env["CustomerMatching__Postcode"] = matchPostcode.Value.ToString();
            if (origin is not null)
                env["Frontend__Origins__0"] = origin;
            if (approvalMaximum is not null)
                env["DemoApprovals__MaximumAmount"] = approvalMaximum;
            env["Firebase__ProjectId"] = "demo-policy-admin";
            env["FIREBASE_AUTH_EMULATOR_HOST"] = "127.0.0.1:9099";
        }

        process = Process.Start(start) ?? throw new InvalidOperationException("API did not start");
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    public HttpClient DemoClient(string subject)
    {
        const string project = "demo-policy-admin";
        var now = DateTime.UtcNow;
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = $"https://securetoken.google.com/{project}",
            Audience = project,
            IssuedAt = now.AddMinutes(-1),
            NotBefore = now.AddMinutes(-1),
            Expires = now.AddMinutes(5),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = subject,
                ["auth_time"] = new DateTimeOffset(now.AddMinutes(-1)).ToUnixTimeSeconds()
            }
        });
        var demo = new HttpClient { BaseAddress = new Uri(Url), Timeout = TimeSpan.FromSeconds(15) };
        demo.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return demo;
    }

    public async Task Expect(string path, HttpStatusCode status, bool retry = false)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        while (true)
        {
            Assert.False(process.HasExited, "Disposable API exited");
            try
            {
                using var response = await client.GetAsync(Url + path, limit.Token);
                if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
                {
                    using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(limit.Token));
                    var body = json.RootElement;
                    Assert.Equal("Service unavailable", body.GetProperty("title").GetString());
                    Assert.False(body.TryGetProperty("detail", out _));
                    Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
                }
                if (!retry || response.StatusCode == status)
                {
                    Assert.Equal(status, response.StatusCode);
                    return;
                }
            }
            catch (HttpRequestException) when (retry && !process.HasExited)
            {
                // Kestrel may still be binding its socket.
            }
            await Task.Delay(250, limit.Token);
        }
    }

    public void Dispose()
    {
        client.Dispose();
        if (!process.HasExited) process.Kill(entireProcessTree: true);
        process.WaitForExit(15000);
        process.Dispose();
    }
}

[Collection("Acceptance")]
public class ReadinessTests
{
    [Fact]
    public async Task RequiresMigrationAndGrantThenRecoversAfterOutage()
    {
        await using var stack = new Database();
        await stack.Start();
        using var api = new Api(await stack.CreateLogin());
        const string live = "/health/live", ready = "/health/ready";
        await api.Expect(live, HttpStatusCode.OK, retry: true);
        await api.Expect(ready, HttpStatusCode.ServiceUnavailable);
        await stack.Migrate("update");
        await api.Expect(ready, HttpStatusCode.ServiceUnavailable);
        await stack.Grant();
        await api.Expect(ready, HttpStatusCode.OK);
        await stack.StopServer();
        await api.Expect(live, HttpStatusCode.OK);
        await api.Expect(ready, HttpStatusCode.ServiceUnavailable);
        await stack.RestartServer();
        await api.Expect(ready, HttpStatusCode.OK, retry: true);
    }
}
