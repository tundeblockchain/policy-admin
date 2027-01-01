using Microsoft.Extensions.DependencyInjection;
using PolicyAdmin.Repository;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Quotations;
using PolicyAdmin.Service.Publications;
using PolicyAdmin.Service.Questionnaires;
using PolicyAdmin.Service.Simulations;
using PolicyAdmin.Service.Applications;

namespace PolicyAdmin.Service;

public static class ServiceRegistration
{
    public static void AddPolicyAdminServices(this IServiceCollection services)
    {
        services.AddRepositories();
        services.AddRateImports();
        services.AddScoped<IPremiumSimulationService, PremiumSimulationService>();
        services.AddScoped<IFormulaService, FormulaService>();
        services.AddScoped<ILevelTermService, LevelTermService>();
        services.AddScoped<IProductVersionService, ProductVersionService>();
        services.AddScoped<IQuestionnaireService, QuestionnaireService>();
        services.AddScoped<IQuestionnaireCatalogService, QuestionnaireCatalogService>();
        services.AddScoped<IQuestionnairePublicationService, QuestionnairePublicationService>();
        services.AddScoped<IAuthorityService, AuthorityService>();
        services.AddScoped<IAuthorityPolicy, AuthorityPolicy>();
        services.AddScoped<IApprovalService, ApprovalService>();
        services.AddScoped<IFormulaPublicationService, FormulaPublicationService>();
        services.AddScoped<IPublicationService, PublicationService>();
        services.AddScoped<IRateReviewService, RateReviewService>();
        services.AddScoped<IQuoteConfigurationService, QuoteConfigurationService>();
        services.AddScoped<IQuoteService, QuoteService>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IPersonalRelationshipService, PersonalRelationshipService>();
        services.AddScoped<ICustomerMergeService, CustomerMergeService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IReadinessService, ReadinessService>();
        services.AddScoped<IAdministrationService, AdministrationService>();
        services.AddScoped<ICustomerRegistrationService, CustomerRegistrationService>();
    }
}
