using System.Data;
using Dapper;
using Npgsql;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Repository.Repositories;

internal sealed class QuestionnaireRepository(Lazy<NpgsqlDataSource> source) : IQuestionnaireRepository
{
    public async Task<AccessResult<QuestionnaireCatalog>> FetchOrAppendAsync(Guid productVersionId,
        Func<AccessSnapshot, string?> authorize,
        Func<QuestionnaireCatalog, AccessResult<QuestionnaireWrite>>? prepare, CancellationToken token)
    {
        await using var db = await source.Value.OpenConnectionAsync(token);
        await using var tx = await db.BeginTransactionAsync(token);
        await db.ExecuteAsync(TransactionLocks.SharedAccess(tx, token));
        var username = authorize(await AccessRepository.Snapshot(db, tx, token));
        if (username == null)
            return new(AccessOutcome.Forbidden);

        var products = await ProductVersionRepository.FetchVersionsAsync(db, tx, token);
        if (!products.Any(product => product.ProductVersionId == productVersionId))
            return new(AccessOutcome.Missing);

        var catalog = await FetchCatalogAsync(db, tx, productVersionId, token);
        if (prepare != null)
        {
            var decision = prepare(catalog);
            if (decision.Outcome != AccessOutcome.Allowed || decision.Data is null)
                return new(decision.Outcome);

            var command = BuildAppendCommand(tx, productVersionId, username, decision.Data, token);
            await db.ExecuteAsync(command);
            catalog = await FetchCatalogAsync(db, tx, productVersionId, token);
        }

        await tx.CommitAsync(token);
        return new(AccessOutcome.Allowed, catalog);
    }

    private static async Task<QuestionnaireCatalog> FetchCatalogAsync(NpgsqlConnection db, NpgsqlTransaction tx,
        Guid productVersionId, CancellationToken token)
    {
        async Task<T[]> FetchRowsAsync<T>(string procedure, string key, Guid id, string output)
        {
            var parameters = new DynamicParameters();
            parameters.Add(key, id);
            parameters.Add(output, direction: ParameterDirection.Output);
            await db.ExecuteAsync(new CommandDefinition(procedure, parameters, tx,
                commandType: CommandType.StoredProcedure, cancellationToken: token));
            return parameters.Get<T[]>(output);
        }

        var forms = await FetchRowsAsync<QuestionnaireRow>("pas.\"QuestionnaireVersion_f\"", "ProductVersionId",
            productVersionId, "Versions");
        List<RuleVersionRow> rules = [];
        foreach (var form in forms)
            rules.AddRange(await FetchRowsAsync<RuleVersionRow>("pas.\"RuleVersion_f\"", "QuestionnaireVersionId",
                form.QuestionnaireVersionId, "Versions"));

        List<SimulationRow> simulations = [];
        foreach (var rule in rules)
            simulations.AddRange(await FetchRowsAsync<SimulationRow>("pas.\"RuleSimulation_f\"", "RuleVersionId",
                rule.RuleVersionId, "Simulations"));
        return new(forms, rules.ToArray(), simulations.ToArray());
    }

    private static CommandDefinition BuildAppendCommand(NpgsqlTransaction tx, Guid productVersionId, string username,
        QuestionnaireWrite write, CancellationToken token)
    {
        var parameters = new DynamicParameters();
        parameters.Add("ChangedBy", username);
        string procedure;
        switch (write)
        {
            case SaveQuestionnaire form:
                procedure = "pas.\"QuestionnaireVersion_u\"";
                parameters.Add("ProductVersionId", productVersionId);
                parameters.Add("QuestionnaireVersionId", form.QuestionnaireVersionId);
                parameters.Add("Fields", form.Fields, DbType.Object);
                break;
            case SaveRules rules:
                procedure = "pas.\"RuleVersion_u\"";
                parameters.Add("QuestionnaireVersionId", rules.QuestionnaireVersionId);
                parameters.Add("RuleVersionId", rules.RuleVersionId);
                parameters.Add("Rules", rules.Rules, DbType.Object);
                break;
            case SaveSimulation run:
                procedure = "pas.\"RuleSimulation_u\"";
                parameters.Add("SimulationId", run.SimulationId);
                parameters.Add("ProductVersionId", productVersionId);
                parameters.Add("QuestionnaireVersionId", run.QuestionnaireVersionId);
                parameters.Add("RuleVersionId", run.RuleVersionId);
                parameters.Add("Scenario", run.Scenario);
                parameters.Add("Outcome", run.Outcome);
                parameters.Add("MatchedRuleCodes", run.MatchedRuleCodes);
                parameters.Add("Answers", run.Answers, DbType.Object);
                break;
            default:
                throw new DataException("Unsupported questionnaire change.");
        }

        return new(procedure, parameters, tx, commandType: CommandType.StoredProcedure, cancellationToken: token);
    }
}
