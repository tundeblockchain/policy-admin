using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Publications;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PublicationSubmission(string Kind, Guid VersionId);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PublicationChange(long Revision, string? Reason = null);

public sealed record PublicationItem(Guid Id, string Kind, Guid VersionId, Guid ProductVersionId,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo, string Status, string Maker, string? Checker, long Revision,
    string? Reason, bool CanApprove, bool CanReject, bool CanRefer, bool CanResubmit, bool CanWithdraw,
    ProductVersion Product, RateVersionSummary? Rate);

public sealed record QuoteConfiguration(ProductVersion Product, RateVersionSummary Rate);
