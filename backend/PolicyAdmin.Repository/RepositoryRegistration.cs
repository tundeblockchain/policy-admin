using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Repositories;

namespace PolicyAdmin.Repository;

public static class RepositoryRegistration
{
    public static void AddRepositories(this IServiceCollection services)
    {
        services.AddSingleton(provider => CreateDataSource(provider.GetRequiredService<IConfiguration>()));
        // Resolve inside the service's failure boundary. DI retains ownership of the pool.
        services.AddSingleton(provider => new Lazy<NpgsqlDataSource>(provider.GetRequiredService<NpgsqlDataSource>));
        services.AddScoped<IReadinessRepository, ReadinessRepository>();
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddScoped<IAccessRepository, AccessRepository>();
        services.AddScoped<IAuthorityRepository, AuthorityRepository>();
        services.AddScoped<IApprovalRepository, ApprovalRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICustomerMergeRepository, CustomerMergeRepository>();
    }

    private static NpgsqlDataSource CreateDataSource(IConfiguration configuration)
    {
        var value = configuration.GetConnectionString(ConnectionStringNames.PolicyAdmin);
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
    }
}
