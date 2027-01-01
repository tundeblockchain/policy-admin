using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Quotations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuoteLife([property: JsonRequired] bool Smoker, DateOnly? DateOfBirth = null,
    string? CustomerReference = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuoteRequest(string Kind, DateOnly ProposedStartDate, QuoteLife FirstLife,
    int TermYears, string Frequency, decimal LifeCoverGbp, QuoteLife? SecondLife = null,
    string? CriticalIllness = null, decimal? CriticalIllnessGbp = null);

public sealed record QuoteBenefit(string BenefitCode, string CoverBand, decimal CoverGbp,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal AnnualRate, decimal BaseGbp,
    decimal MedicalLoadingGbp, decimal OccupationalLoadingGbp, decimal FeeGbp, decimal MinimumAdjustmentGbp,
    decimal TotalGbp);

public sealed record QuoteBreakdown(decimal PolicyFeeGbp, decimal PolicyMinimumAdjustmentGbp, QuoteBenefit[] Benefits);

public sealed record QuoteResponse(string Reference, decimal AnnualGbp, decimal RegularInstalmentGbp,
    decimal LastInstalmentGbp, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    QuoteBreakdown? Breakdown);

public sealed record QuoteResult(AccessOutcome Outcome, QuoteResponse? Data = null, string? Failure = null,
    string? EligibilityMessage = null)
{
    internal static QuoteResult Invalid(string failure) => new(AccessOutcome.Invalid, Failure: failure);
}
