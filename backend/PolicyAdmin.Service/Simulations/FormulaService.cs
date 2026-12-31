using System.Data;
using Microsoft.Extensions.Configuration;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Rates;

namespace PolicyAdmin.Service.Simulations;

internal sealed class FormulaService(IFormulaRepository repository, IProductVersionRepository products,
    IRateRepository rates, IPremiumSimulationService simulator, IConfiguration configuration) : IFormulaService
{
    private const int DefaultScenarioLimit = 1_000;
    private readonly int maxScenarios = ReadScenarioLimit(configuration);

    private static int ReadScenarioLimit(IConfiguration configuration)
    {
        if (configuration["Simulations:MaxScenarios"] is not { } configured)
            return DefaultScenarioLimit;
        if (int.TryParse(configured, out var limit) && limit > 0)
            return limit;

        throw new InvalidOperationException("Simulations:MaxScenarios must be a positive integer.");
    }

    private static string? Authorize(AccessSnapshot state, AccessActor actor) =>
        AccessPolicy.AuthorizedActor(state, actor.Subject, AccessPolicy.RatesManage)?.Username;

    private static async Task<AccessResult<T>> ExecuteAsync<T>(AccessActor actor, Guid productId,
        Func<Task<AccessResult<T>>> action) where T : class
    {
        var profile = actor.Profile;
        if (profile.BrokerageId != null || !AccessPolicy.ConsistentScope(profile.Roles, null) ||
            !profile.Permissions.Contains(AccessPolicy.RatesManage))
            return new(AccessOutcome.Forbidden);
        if (productId == Guid.Empty)
            return new(AccessOutcome.Invalid);

        try
        {
            return await action();
        }
        catch (Exception ex) when (ex is DbException or DataException or TimeoutException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }

    public Task<AccessResult<FormulaVersion[]>> FetchFormulasAsync(AccessActor actor, Guid productId,
        CancellationToken token) => ExecuteAsync<FormulaVersion[]>(actor, productId, async () =>
            new(AccessOutcome.Allowed, await repository.FetchFormulasAsync(productId, token)));

    public Task<AccessResult<SimulationHeader[]>> FetchBatchesAsync(AccessActor actor, Guid productId,
        CancellationToken token) => ExecuteAsync<SimulationHeader[]>(actor, productId, async () =>
            new(AccessOutcome.Allowed, await repository.FetchBatchesAsync(productId, token)));

    public Task<AccessResult<SimulationDetail>> FetchSimulationAsync(AccessActor actor, Guid productId, Guid batchId,
        CancellationToken token) => ExecuteAsync<SimulationDetail>(actor, productId, async () =>
            await repository.FetchSimulationAsync(productId, batchId, token) is { } history
                ? new(AccessOutcome.Allowed, history) : new(AccessOutcome.Missing));

    public Task<AccessResult<FormulaRequest>> FetchDefaultsAsync(AccessActor actor, Guid productId,
        CancellationToken token) => ExecuteAsync<FormulaRequest>(actor, productId, async () =>
    {
        var product = (await products.FetchProductVersionsAsync(token)).SingleOrDefault(p => p.ProductVersionId == productId);
        if (product is null)
            return new(AccessOutcome.Missing);

        List<BenefitFormula> defaults = [new(BenefitCode.Life)];
        if (product.AllowAccelerated)
            defaults.Add(new(BenefitCode.CriticalIllnessAccelerated));
        if (product.AllowAdditional)
            defaults.Add(new(BenefitCode.CriticalIllnessAdditional));
        var formula = new PremiumFormula(productId, Guid.Empty, defaults);
        var terms = defaults.Select(t => new FormulaTerm(t.BenefitCode.ToString(), t.RateMultiplier,
            t.MedicalLoadingPercent, t.OccupationalLoadingPercent, t.AnnualFeeGbp, t.MinimumAnnualGbp)).ToArray();
        return new(AccessOutcome.Allowed, new(productId, formula.AnnualFeeGbp, formula.MinimumAnnualGbp,
            formula.Rounding.ToString(), terms, maxScenarios));
    });

    public Task<AccessResult<FormulaVersion>> CreateFormulaAsync(AccessActor actor, FormulaRequest input,
        CancellationToken token) => ExecuteAsync<FormulaVersion>(actor, input.ProductVersionId, async () =>
    {
        var row = new FormulaVersion(Guid.NewGuid(), input.ProductVersionId, input.PolicyFeeGbp,
            input.MinimumAnnualGbp, input.Rounding, input.Benefits, string.Empty, DateTime.UnixEpoch);
        if (SimulationMapping.ReadFormula(row) is null)
            return new(AccessOutcome.Invalid);

        var defaults = await FetchDefaultsAsync(actor, input.ProductVersionId, token);
        if (defaults.Data is null)
            return new(defaults.Outcome);
        if (row.Benefits.Any(b => !defaults.Data.Benefits.Any(d => d.BenefitCode == b.BenefitCode)))
            return new(AccessOutcome.Invalid);

        var saved = await repository.SaveFormulaAsync(row, state => Authorize(state, actor), token);
        return saved is null ? new(AccessOutcome.Forbidden) : new(AccessOutcome.Allowed, saved);
    });

    public Task<AccessResult<SimulationDetail>> SimulatePremiumsAsync(AccessActor actor, SimulationRequest input,
        CancellationToken token) => ExecuteAsync<SimulationDetail>(actor, input.ProductVersionId, async () =>
    {
        if (input.Scenarios is null || input.Scenarios.Length > maxScenarios)
            return new(AccessOutcome.Invalid);

        var scenarios = SimulationMapping.ReadScenarios(input.Scenarios);
        if (scenarios is null)
            return new(AccessOutcome.Invalid);

        var versions = await repository.FetchFormulasAsync(input.ProductVersionId, token);
        var rateVersions = await rates.FetchRateVersionsAsync(token);
        var keys = scenarios.SelectMany(s => s.Benefits.Select(s.CreateRateKey)).Distinct().ToArray();
        var current = await FetchBasisAsync(input.CurrentFormulaVersionId, input.CurrentRateVersionId);
        var proposed = await FetchBasisAsync(input.ProposedFormulaVersionId, input.ProposedRateVersionId);
        if (current is null || proposed is null)
            return new(AccessOutcome.Invalid);

        var batch = new SimulationBatch(Guid.NewGuid(), input.ProductVersionId, current, proposed, scenarios);
        var comparison = simulator.ComparePremiums(batch, token);
        if (comparison.Failure != null)
            return new(AccessOutcome.Invalid);

        var detail = SimulationMapping.BuildHistory(batch, comparison);
        var saved = await repository.SaveSimulationAsync(detail, state => Authorize(state, actor), token);
        return saved is null ? new(AccessOutcome.Forbidden) : new(AccessOutcome.Allowed, saved);

        async Task<SimulationBasis?> FetchBasisAsync(Guid formulaId, Guid rateId)
        {
            if (versions.SingleOrDefault(v => v.FormulaVersionId == formulaId) is not { } version ||
                SimulationMapping.ReadFormula(version) is not { } formula ||
                !rateVersions.Any(r => r.RateVersionId == rateId && r.ProductVersionId == input.ProductVersionId))
                return null;

            var values = await repository.FetchRatesAsync(rateId, keys.Select(SimulationMapping.MapKey).ToArray(), token);
            if (values.Length != keys.Length)
                throw new DataException("Incomplete rate lookup.");
            Dictionary<RateKey, decimal> table = [];
            for (var i = 0; i < keys.Length; i++)
                if (values[i].AnnualRate is decimal value)
                    table.Add(keys[i], value);
            return new(formula, new(input.ProductVersionId, rateId, table));
        }
    });
}
