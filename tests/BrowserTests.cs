using System.Diagnostics;
using System.Net;
using DotNet.Testcontainers.Builders;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public class BrowserTests
{
    [Fact]
    public async Task PlaywrightJourneys()
    {
        var edge = Environment.GetEnvironmentVariable("PAS_BROWSER") == "edge";
        if (Environment.GetEnvironmentVariable("PAS_REUSE_NODE_MODULES") != "1")
        {
            foreach (var folder in new[] { "frontend", "tests" })
                await Run(folder, "npm", "ci --prefix . --no-audit --no-fund");
            await Run("frontend", "npm", "run check");
            if (!edge)
                await Run("tests", "node", "node_modules/@playwright/test/cli.js install chromium");
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        await using var image = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(Path.Combine(Database.Root, "infrastructure/local/auth"))
            .WithDockerfile("Dockerfile")
            .Build();
        await image.CreateAsync(timeout.Token);
        var password = Database.Secret();
        var port = Database.FreePort();
        await using var auth = Database.LocalPort(new ContainerBuilder(image), port, 9099)
            .WithEnvironment("PAS_DEMO_PASSWORD", password)
            .WithEnvironment("FIREBASE_AUTH_EMULATOR_HOST", "127.0.0.1:9099")
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Synthetic Auth identities ready"))
            .Build();
        await auth.StartAsync(timeout.Token);

        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var connection = await stack.CreateLogin();
        await stack.Grant();
        using var api = new Api(connection, demo: true);
        await api.Expect("/health/ready", HttpStatusCode.OK, retry: true);
        await Run("tests", "node", "browser.mjs", new()
        {
            ["PAS_TEST_API"] = api.Url,
            ["PAS_TEST_AUTH"] = port.ToString(),
            ["PAS_TEST_PASSWORD"] = password,
            ["PAS_TEST_EDGE"] = edge ? "1" : "0",
            ["DEBUG"] = "",
            ["PWDEBUG"] = "0"
        });
    }

    private static async Task Run(string folder, string executable, string arguments,
        Dictionary<string, string>? settings = null)
    {
        var batch = OperatingSystem.IsWindows() && executable == "npm";
        var start = new ProcessStartInfo(batch ? "cmd.exe" : executable,
            batch ? $"/d /c npm.cmd {arguments}" : arguments)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.Combine(Database.Root, folder)
        };
        if (settings != null)
            foreach (var pair in settings)
                start.Environment[pair.Key] = pair.Value;

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Failed to launch test tool");
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        try
        {
            await process.WaitForExitAsync(limit.Token);
            Assert.True(process.ExitCode == 0, $"{executable} {arguments} failed in {folder}");
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
    }
}
