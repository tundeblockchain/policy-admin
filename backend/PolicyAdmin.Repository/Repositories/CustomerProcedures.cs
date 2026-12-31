using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class CustomerProcedures(NpgsqlTransaction transaction, CancellationToken token)
{
    private CommandDefinition Call(string name, object parameters) =>
        new(name, parameters, transaction, commandType: CommandType.StoredProcedure, cancellationToken: token);

    private static DynamicParameters Scope(CustomerFilter filter)
    {
        var parameters = new DynamicParameters();
        parameters.Add("brokerage_id", filter.BrokerageId, DbType.String);
        parameters.Add("assigned_subject", filter.AssignedSubject, DbType.String);
        return parameters;
    }

    public CommandDefinition BuildSearchCommand(CustomerFilter filter, string search)
    {
        var parameters = Scope(filter);
        parameters.Add("search_text", search);
        parameters.Add("customers", direction: ParameterDirection.Output);
        return Call("pas.\"CustomerSearchRows_f\"", parameters);
    }

    public CommandDefinition BuildFetchMatchCandidatesCommand(MatchFilter filter)
    {
        var parameters = Scope(filter.Scope);
        parameters.Add("birth_date", filter.BirthDate?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("effective_date", filter.EffectiveFrom.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("address_use", filter.Use.ToString());
        parameters.Add("candidates", direction: ParameterDirection.Output);
        return Call("pas.\"CustomerMatchesRows_f\"", parameters);
    }

    public CommandDefinition BuildFetchCustomerCommand(CustomerFilter filter, string reference)
    {
        var parameters = Scope(filter);
        parameters.Add("customer_reference", reference);
        parameters.Add("customer", direction: ParameterDirection.Output);
        parameters.Add("addresses", direction: ParameterDirection.Output);
        return Call("pas.\"CustomerRows_f\"", parameters);
    }

    public CommandDefinition BuildFetchRelationshipsCommand(CustomerFilter filter, string reference)
    {
        var parameters = Scope(filter);
        parameters.Add("customer_reference", reference);
        parameters.Add("source_visible", direction: ParameterDirection.Output);
        parameters.Add("relationships", direction: ParameterDirection.Output);
        return Call("pas.\"CustomerRelationshipRows_f\"", parameters);
    }

    public CommandDefinition BuildAllocateReferenceCommand()
    {
        var parameters = new DynamicParameters();
        parameters.Add("allocated_number", direction: ParameterDirection.Output);
        return Call("pas.\"CustomerNumber_f\"", parameters);
    }

    public CommandDefinition BuildRegisterCommand(IndividualCustomer customer, string actor)
    {
        var (personal, employment, contact) = customer.Details;
        var parameters = new DynamicParameters(new
        {
            request_id = Guid.NewGuid().ToString("N"),
            actor,
            customer_reference = customer.Reference,
            title = personal.Title,
            given_names = personal.GivenNames,
            surname = personal.Surname,
            nationality = personal.Nationality,
            country_of_birth = personal.CountryOfBirth,
            country_of_residence = personal.CountryOfResidence,
            occupation = employment.Occupation,
            employment_status = employment.Status,
            employer = employment.Employer,
            email = contact.Email,
            mobile = contact.Mobile,
            telephone = contact.Telephone,
            preferred_method = contact.PreferredMethod,
            marketing_email = contact.MarketingEmail,
            marketing_sms = contact.MarketingSms,
            marketing_phone = contact.MarketingPhone,
            marketing_post = contact.MarketingPost,
            identity_status = customer.Checks.IdentityStatus,
            screening_status = customer.Checks.ScreeningStatus
        });
        parameters.Add("birth_date", personal.DateOfBirth.ToDateTime(TimeOnly.MinValue), DbType.Date);
        return Call("pas.\"Customer_u\"", parameters);
    }

    public CommandDefinition BuildSaveAddressCommand(CustomerAddress row, string actor, DateOnly? previousStart)
    {
        var parameters = new DynamicParameters(new
        {
            request_id = Guid.NewGuid().ToString("N"),
            actor,
            customer_reference = row.CustomerReference,
            address_use = row.Use.ToString(),
            address_source = row.Source.ToString(),
            line1 = row.Address.Line1,
            line2 = row.Address.Line2,
            town = row.Address.Town,
            county = row.Address.County,
            postcode = row.Address.Postcode,
            country = row.Address.Country
        });
        parameters.Add("effective_from", row.EffectiveFrom.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("effective_until", row.EffectiveUntilExclusive?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parameters.Add("previous_start", previousStart?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        return Call("pas.\"CustomerAddress_u\"", parameters);
    }
}
