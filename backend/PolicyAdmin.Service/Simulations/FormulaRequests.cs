using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Simulations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record FormulaRequest(Guid ProductVersionId, decimal PolicyFeeGbp, decimal MinimumAnnualGbp,
    string Rounding, FormulaTerm[] Benefits, int? MaxScenarios = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SimulationRequest(Guid ProductVersionId, Guid CurrentFormulaVersionId, Guid CurrentRateVersionId,
    Guid ProposedFormulaVersionId, Guid ProposedRateVersionId, ScenarioRequest[] Scenarios);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ScenarioRequest(DateOnly ProposedStartDate, [property: JsonRequired] int FirstAge,
    [property: JsonRequired] bool FirstSmoker, int? SecondAge, bool? SecondSmoker, int TermYears,
    string Frequency, CoverRequest[] Covers);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CoverRequest(string BenefitCode, string CoverBand, decimal CoverGbp);
