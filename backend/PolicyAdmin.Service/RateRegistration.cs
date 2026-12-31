using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Repositories;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Rates;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service;

internal static class RateRegistration
{
    internal static void AddRateImports(this IServiceCollection services)
    {
        services.AddSingleton(provider =>
            RateImportLimits.ReadConfiguration(provider.GetRequiredService<IConfiguration>()));
        services.AddScoped<IRateRepository, RateRepository>();
        services.AddScoped<IRateImportService, RateImportService>();
        services.AddScoped<IRateDraftService, RateDraftService>();
    }
}
