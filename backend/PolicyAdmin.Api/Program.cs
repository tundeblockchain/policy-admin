using Npgsql;
using PolicyAdmin.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddSingleton(services =>
{
    var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("PolicyAdmin");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Set ConnectionStrings__PolicyAdmin to the API login.");

    return NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(connectionString)
    {
        Timeout = 3,
        CommandTimeout = 3,
        IncludeErrorDetail = false,
        LogParameters = false
    });
});
builder.Services.AddScoped<IReadinessRepository, ReadinessRepository>();
builder.Services.AddScoped<ReadinessService>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapHealthRoutes();
app.Run();

public partial class Program;
