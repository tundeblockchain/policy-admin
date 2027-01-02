using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using Npgsql;

namespace PolicyAdmin.AcceptanceTests;

internal sealed class Database : IAsyncDisposable
{
    public static readonly string Root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
    private readonly INetwork network = new NetworkBuilder().Build();
    private readonly IContainer postgres;
    private readonly IContainer liquibase;
    private readonly string password = Secret();
    private readonly int port = FreePort();

    public static string Secret() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));

    public static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    public static ContainerBuilder LocalPort(ContainerBuilder builder, int host, int container) =>
        builder.WithPortBinding(host, container).WithCreateParameterModifier(parameters =>
        {
            var bindings = parameters.HostConfig?.PortBindings?[$"{container}/tcp"]
                ?? throw new InvalidOperationException("Missing loopback port binding");
            foreach (var binding in bindings)
                binding.HostIP = "127.0.0.1";
        });

    public Database()
    {
        // Pin the loopback port so the same API can reconnect after restarting PostgreSQL.
        postgres = LocalPort(new ContainerBuilder("postgres:17.6-alpine"), port, 5432)
            .WithNetwork(network).WithNetworkAliases("postgres")
            .WithEnvironment("POSTGRES_USER", "pas_local")
            .WithEnvironment("POSTGRES_DB", "policy_admin")
            .WithEnvironment("POSTGRES_PASSWORD", password)
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-schema.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-publication.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-questionnaires.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-questionnaire-publication.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-simulation.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-formula-publication.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-quotation.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-application.sql")), DirectoryPath.Of("/tmp/"))
            .WithResourceMapping(FilePath.Of(Path.Combine(Root, "database/verify-underwriting.sql")), DirectoryPath.Of("/tmp/"))
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilCommandIsCompleted("pg_isready", "-h", "127.0.0.1", "-U", "pas_local", "-d", "policy_admin"))
            .Build();

        liquibase = new ContainerBuilder("liquibase/liquibase:4.33.0")
            .WithNetwork(network)
            .WithResourceMapping(DirectoryPath.Of(Path.Combine(Root, "database")), DirectoryPath.Of("/liquibase/changelog/"))
            .WithEnvironment("LIQUIBASE_COMMAND_URL", "jdbc:postgresql://postgres:5432/policy_admin")
            .WithEnvironment("LIQUIBASE_COMMAND_USERNAME", "pas_local")
            .WithEnvironment("LIQUIBASE_COMMAND_PASSWORD", password)
            .WithEnvironment("LIQUIBASE_COMMAND_CHANGELOG_FILE", "changelog/baseline.xml")
            .WithEnvironment("LIQUIBASE_COMMAND_CONTEXT_FILTER", "demo")
            .WithEntrypoint("sleep").WithCommand("infinity").Build();
    }

    public async Task Start()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        await network.CreateAsync(limit.Token);
        await postgres.StartAsync(limit.Token);
        await liquibase.StartAsync(limit.Token);
    }

    public Task StopServer() => postgres.StopAsync();
    public Task RestartServer() => postgres.StartAsync();

    public Task Migrate(params string[] args) => Execute(liquibase, ["liquibase", .. args]);
    public Task Run(params string[] args) => Execute(postgres, args);

    private static async Task Execute(IContainer container, string[] command)
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var result = await container.ExecAsync(command, limit.Token);
        Assert.True(result.ExitCode == 0, $"{command[0]} exited with {result.ExitCode}");
    }

    private string Connection(string user, string secret, string name, bool pooling = false) => new NpgsqlConnectionStringBuilder
    {
        Host = "127.0.0.1", Port = port, Username = user, Password = secret, Database = name,
        Pooling = pooling, Timeout = 5, CommandTimeout = 20
    }.ConnectionString;

    public async Task<NpgsqlConnection> Open(string name = "policy_admin")
    {
        var db = new NpgsqlConnection(Connection("pas_local", password, name));
        await db.OpenAsync();
        return db;
    }

    public async Task<string> CreateLogin()
    {
        var secret = Secret();
        await using var db = await Open();
        await using var command = new NpgsqlCommand($"CREATE ROLE pas_probe LOGIN PASSWORD '{secret}'", db);
        await command.ExecuteNonQueryAsync();
        return Connection("pas_probe", secret, "policy_admin", pooling: true);
    }

    public async Task Grant()
    {
        await using var db = await Open();
        await using var command = new NpgsqlCommand("GRANT pas_api TO pas_probe", db);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await using var disposeNetwork = network;
        await using var disposeDb = postgres;
        await liquibase.DisposeAsync();
    }
}
