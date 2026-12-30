using PolicyAdmin.Api.Auth;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.AddProfileAccess();

var app = builder.Build();
app.MapProfileAccess();
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.Run();

public partial class Program;
