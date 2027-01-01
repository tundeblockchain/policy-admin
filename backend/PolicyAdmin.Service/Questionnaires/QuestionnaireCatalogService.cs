using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Questionnaires;

internal sealed class QuestionnaireCatalogService(IQuestionnaireRepository repository,
    IQuestionnaireService engine) : IQuestionnaireCatalogService
{
    public Task<AccessResult<QuestionnaireCatalog>> FetchCatalogAsync(AccessActor actor, Guid product,
        CancellationToken token) => ExecuteAsync(actor, product, null, token);

    public Task<AccessResult<QuestionnaireCatalog>> CreateQuestionnaireAsync(AccessActor actor, Guid product,
        QuestionnaireInput input, CancellationToken token) => ExecuteAsync(actor, product, _ =>
    {
        var id = Guid.NewGuid();
        var questionnaire = MapFields(product, id, input.Fields);
        if (questionnaire == null || engine.ValidateQuestionnaire(questionnaire) != null)
            return new(AccessOutcome.Invalid);

        return new(AccessOutcome.Allowed, new SaveQuestionnaire(id, input.Fields));
    }, token);

    public Task<AccessResult<QuestionnaireCatalog>> CreateRulesAsync(AccessActor actor, Guid product,
        RulesInput input, CancellationToken token) => ExecuteAsync(actor, product, catalog =>
    {
        var form = FindQuestionnaire(catalog, input.QuestionnaireVersionId);
        if (form == null)
            return new(AccessOutcome.Missing);

        var id = Guid.NewGuid();
        var rules = MapRules(form.QuestionnaireVersionId, id, input.Rules);
        if (rules == null || engine.ValidateRuleVersion(form, rules) != null)
            return new(AccessOutcome.Invalid);

        return new(AccessOutcome.Allowed, new SaveRules(form.QuestionnaireVersionId, id, input.Rules));
    }, token);

    public async Task<AccessResult<QuestionnairePreview>> PreviewQuestionnaireAsync(AccessActor actor, Guid product,
        PreviewInput input, CancellationToken token)
    {
        var result = await FetchCatalogAsync(actor, product, token);
        if (result.Data is not { } catalog)
            return new(result.Outcome);

        var form = FindQuestionnaire(catalog, input.QuestionnaireVersionId);
        if (form == null)
            return new(AccessOutcome.Missing);

        return new(AccessOutcome.Allowed, engine.PreviewQuestionnaire(form, input.Answers));
    }

    public Task<AccessResult<QuestionnaireCatalog>> SimulateUnderwritingAsync(AccessActor actor, Guid product,
        SimulationInput input, CancellationToken token) => ExecuteAsync(actor, product, catalog =>
    {
        var form = FindQuestionnaire(catalog, input.QuestionnaireVersionId);
        var row = catalog.Rules.SingleOrDefault(rule => rule.RuleVersionId == input.RuleVersionId &&
            rule.QuestionnaireVersionId == input.QuestionnaireVersionId);
        if (form == null || row == null)
            return new(AccessOutcome.Missing);

        var rules = MapRules(row.QuestionnaireVersionId, row.RuleVersionId, row.Rules);
        if (rules == null || engine.SimulateUnderwriting(form, rules, input.Scenario, input.Answers)
                .Simulation is not { } run)
            return new(AccessOutcome.Invalid);

        return new(AccessOutcome.Allowed, new SaveSimulation(run.SimulationId, run.QuestionnaireVersionId,
            run.RuleVersionId, run.Scenario, run.Outcome.ToString(), run.MatchedRuleCodes.ToArray(),
            run.Answers.Select(a => new SimulationAnswerRow(a.FieldCode, a.Occurrence, a.Values.ToArray())).ToArray()));
    }, token);

    private async Task<AccessResult<QuestionnaireCatalog>> ExecuteAsync(AccessActor actor, Guid product,
        Func<QuestionnaireCatalog, AccessResult<QuestionnaireWrite>>? prepare, CancellationToken token)
    {
        const string permission = AccessPolicy.ProductsManage;
        if (actor.Profile.BrokerageId != null || !actor.Profile.Permissions.Contains(permission) ||
            !AccessPolicy.ConsistentScope(actor.Profile.Roles, null))
            return new(AccessOutcome.Forbidden);

        try
        {
            return await repository.FetchOrAppendAsync(product,
                state => AccessPolicy.AuthorizedActor(state, actor.Subject, permission)?.Username, prepare, token);
        }
        catch (Exception error) when (error is DbException or TimeoutException or DataException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }

    private static QuestionnaireVersion? FindQuestionnaire(QuestionnaireCatalog catalog, Guid id) =>
        catalog.Questionnaires.SingleOrDefault(q => q.QuestionnaireVersionId == id) is { } row
            ? MapFields(row.ProductVersionId, id, row.Fields) : null;

    internal static QuestionnaireVersion? MapFields(Guid product, Guid id, QuestionFieldRow[] fields)
    {
        if (fields == null || fields.Any(f => f == null || !ValidName<QuestionKind>(f.Kind)))
            return null;

        return new(product, id, fields.Select(f => new QuestionField(f.Code, f.Position, f.Label,
            Enum.Parse<QuestionKind>(f.Kind), f.Required, f.Options, f.ParentCode, f.VisibleWhenCode,
            f.VisibleWhenValue)).ToArray());
    }

    internal static RuleVersion? MapRules(Guid questionnaire, Guid id, RuleRow[] rules)
    {
        if (rules == null || rules.Any(r => r == null || !ValidName<RuleOperator>(r.Operator) ||
            !ValidName<SimulationOutcome>(r.Outcome)))
            return null;

        return new(questionnaire, id, rules.Select(r => new UnderwritingRule(r.Code, r.Position, r.FieldCode,
            Enum.Parse<RuleOperator>(r.Operator), r.Operand, Enum.Parse<SimulationOutcome>(r.Outcome),
            r.Reason)).ToArray());
    }

    private static bool ValidName<T>(string? name) where T : struct, Enum =>
        Enum.TryParse<T>(name, out var result) && Enum.IsDefined(result) && result.ToString() == name;
}
