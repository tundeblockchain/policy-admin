using System.Globalization;
using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Publications;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record FormulaSubmission(Guid FormulaVersionId, DateOnly EffectiveFrom, DateOnly? EffectiveTo);

public sealed record FormulaPublicationItem(Guid Id, Guid VersionId, Guid ProductVersionId,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo, string Status, string Maker, string? Checker, long Revision,
    string? Reason, bool CanApprove, bool CanRefer, bool CanReject, bool CanResubmit, bool CanWithdraw,
    FormulaReview Formula)
{
    public string Kind => "Formula";
}

public sealed record FormulaReview(Guid FormulaVersionId, Guid ProductVersionId, decimal PolicyFeeGbp,
    decimal MinimumAnnualGbp, string Rounding, FormulaReviewTerm[] Benefits, string ChangedBy, DateTime DateModified)
{
    // The checker's browser must preserve every digit even when a factor exceeds JavaScript number precision.
    internal static FormulaReview FromVersion(FormulaVersion version) =>
        new(version.FormulaVersionId, version.ProductVersionId, version.PolicyFeeGbp, version.MinimumAnnualGbp,
            version.Rounding, version.Benefits.Select(term => new FormulaReviewTerm(term.BenefitCode,
                term.RateMultiplier.ToString(CultureInfo.InvariantCulture),
                term.MedicalLoadingPercent.ToString(CultureInfo.InvariantCulture),
                term.OccupationalLoadingPercent.ToString(CultureInfo.InvariantCulture),
                term.AnnualFeeGbp, term.MinimumAnnualGbp)).ToArray(), version.ChangedBy, version.DateModified);
}

public sealed record FormulaReviewTerm(string BenefitCode, string RateMultiplier, string MedicalLoadingPercent,
    string OccupationalLoadingPercent, decimal AnnualFeeGbp, decimal MinimumAnnualGbp);
