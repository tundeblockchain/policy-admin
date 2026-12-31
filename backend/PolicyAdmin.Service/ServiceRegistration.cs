using Microsoft.Extensions.DependencyInjection;
using PolicyAdmin.Repository;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service;

public static class ServiceRegistration
{
    public static void AddPolicyAdminServices(this IServiceCollection services)
    {
        services.AddRepositories();
        services.AddScoped<IAuthorityService, AuthorityService>();
        services.AddScoped<IAuthorityPolicy, AuthorityPolicy>();
        services.AddScoped<IApprovalService, ApprovalService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IPersonalRelationshipService, PersonalRelationshipService>();
        services.AddScoped<ICustomerMergeService, CustomerMergeService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IReadinessService, ReadinessService>();
        services.AddScoped<IAdministrationService, AdministrationService>();
        services.AddScoped<ICustomerRegistrationService, CustomerRegistrationService>();
    }
}
