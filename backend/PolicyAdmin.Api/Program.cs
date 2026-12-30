using Npgsql;
using PolicyAdmin.Api;
using PolicyAdmin.Api.Auth;
using PolicyAdmin.Api.Administration;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddSingleton(services =>
{
    var value = services.GetRequiredService<IConfiguration>()
        .GetConnectionString(ConnectionStringNames.PolicyAdmin);
    try
    {
        var settings = new NpgsqlConnectionStringBuilder(value ?? string.Empty)
        {
            Timeout = 3,
            CommandTimeout = 3,
            IncludeErrorDetail = false,
            LogParameters = false
        };
        if (!string.IsNullOrWhiteSpace(settings.Host))
            return NpgsqlDataSource.Create(settings);
    }
    catch (Exception error) when (error is ArgumentException or FormatException or InvalidOperationException
                                 or OverflowException or NotSupportedException)
    {
        // Parser errors can include connection settings. Never propagate their contents.
    }

    throw new NpgsqlException("Database configuration is unavailable.");
});
// Resolve inside the service's failure boundary. The DI container still owns the pool.
builder.Services.AddSingleton(services => new Lazy<NpgsqlDataSource>(
    () => services.GetRequiredService<NpgsqlDataSource>()));
builder.Services.AddScoped<IReadinessRepository, ReadinessRepository>();
builder.Services.AddScoped<ReadinessService>();

builder.AddProfileAccess();
builder.Services.AddScoped<IAccessRepository, AccessRepository>();
var app = builder.Build();
app.MapProfileAccess();
app.MapAdministration();
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapHealthRoutes();
app.Run();

public partial class Program;
