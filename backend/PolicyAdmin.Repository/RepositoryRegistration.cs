using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Npgsql.NameTranslation;
using PolicyAdmin.Repository.Models;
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
        services.AddScoped<IProductVersionRepository, ProductVersionRepository>();
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddScoped<IQuestionnaireRepository, QuestionnaireRepository>();
        services.AddScoped<IQuestionnairePublicationRepository, QuestionnairePublicationRepository>();
        services.AddScoped<IFormulaRepository, FormulaRepository>();
        services.AddScoped<IPublicationRepository, PublicationRepository>();
        services.AddScoped<IRateReviewRepository, RateReviewRepository>();
        services.AddScoped<IReadinessRepository, ReadinessRepository>();
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddScoped<IAccessRepository, AccessRepository>();
        services.AddScoped<IAuthorityRepository, AuthorityRepository>();
        services.AddScoped<IApprovalRepository, ApprovalRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<IPersonalRelationshipRepository, PersonalRelationshipRepository>();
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
                return BuildDataSource(settings);
        }
        catch (Exception error) when (error is ArgumentException or FormatException or InvalidOperationException
                                     or OverflowException or NotSupportedException)
        {
            // Parser errors can include connection settings. Never propagate their contents.
        }

        throw new NpgsqlException("Database configuration is unavailable.");
    }

    private static NpgsqlDataSource BuildDataSource(NpgsqlConnectionStringBuilder settings)
    {
        var builder = new NpgsqlDataSourceBuilder(settings.ConnectionString);
        var names = new NpgsqlNullNameTranslator();
        builder.MapComposite<FormulaTerm>("pas.formula_benefit", names);
        builder.MapComposite<FormulaVersion>("pas.formula_version_result", names);
        builder.MapComposite<SimulationHeader>("pas.simulation_batch_result", names);
        builder.MapComposite<ScenarioRow>("pas.simulation_scenario", names);
        builder.MapComposite<CoverRow>("pas.simulation_cover", names);
        builder.MapComposite<PremiumRow>("pas.simulation_result", names);
        builder.MapComposite<BreakdownRow>("pas.simulation_benefit", names);
        builder.MapComposite<SimulationKey>("pas.simulation_rate_key", names);
        builder.MapComposite<SimulationRate>("pas.simulation_rate_result", names);
        builder.MapComposite<ProductVersion>("pas.product_version_result", names);
        builder.MapComposite<CoverBandRow>("pas.cover_band_result", names);
        builder.MapComposite<QuoteRow>("pas.quote_input", names);
        builder.MapComposite<QuoteActionRow>("pas.quote_action_result", names);
        builder.MapComposite<StoredQuote>("pas.stored_quote_result", names);
        builder.MapComposite<QuestionFieldRow>("pas.questionnaire_field", names);
        builder.MapComposite<QuestionnaireRow>("pas.questionnaire_version_result", names);
        builder.MapComposite<RuleRow>("pas.underwriting_rule", names);
        builder.MapComposite<RuleVersionRow>("pas.rule_version_result", names);
        builder.MapComposite<SimulationAnswerRow>("pas.simulation_answer", names);
        builder.MapComposite<ApplicationRevisionRow>("pas.application_revision", names);
        builder.MapComposite<ApplicationLifeRow>("pas.application_life", names);
        builder.MapComposite<ApplicationMatchRow>("pas.application_match", names);
        builder.MapComposite<UnderwritingLoadingRow>("pas.underwriting_loading", names);
        builder.MapComposite<UnderwritingTermRow>("pas.underwriting_term", names);
        builder.MapComposite<UnderwritingActionRow>("pas.underwriting_action", names);
        builder.MapComposite<SimulationRow>("pas.rule_simulation_result", names);
        builder.MapComposite<FormulaPublicationRow>("pas.formula_publication_result", names);
        builder.MapComposite<PublicationRow>("pas.publication_result", names);
        builder.MapComposite<QuestionnairePublicationRow>("pas.questionnaire_publication_result", names);
        builder.MapComposite<PublicationRate>("pas.publication_rate_result", names);
        builder.MapComposite<ManagedUser>("pas.manageduser_result", names);
        builder.MapComposite<ManagedRole>("pas.managedrole_result", names);
        builder.MapComposite<ApprovalRow>("pas.approvalrow_result", names);
        builder.MapComposite<AuthorityLimit>("pas.authoritylimit_result", names);
        builder.MapComposite<CustomerSummary>("pas.customersummary_result", names);
        builder.MapComposite<CustomerRow>("pas.customerrow_result", names);
        builder.MapComposite<AddressRow>("pas.addressrow_result", names);
        builder.MapComposite<CustomerRelationship>("pas.customerrelationship_result", names);
        builder.MapComposite<MatchCandidate>("pas.matchcandidate_result", names);
        builder.MapComposite<MergeRow>("pas.mergerow_result", names);
        builder.MapComposite<MergeCustomer>("pas.mergecustomer_result", names);
        builder.MapComposite<PersonalRelationshipRow>("pas.personalrelationship_result", names);
        return builder.Build();
    }
}
