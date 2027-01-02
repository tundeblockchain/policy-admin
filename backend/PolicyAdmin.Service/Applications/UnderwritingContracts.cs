using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Underwriting;

namespace PolicyAdmin.Service.Applications;

// Shared integer codes match the append-only action history. Fetch is never persisted.
public enum UnderwritingOperation
{
    Fetch = 0, Claim = 1, Request = 2, Receive = 3, Decide = 4, Offer = 5,
    Accept = 6, Review = 7, Approve = 8, Remind = 9, PendingDecision = 10,
    Reassign = 11, Attach = 12, Renew = 13
}

public enum EvidenceCategory
{
    MedicalReport = 1, Examination = 2, Financial = 3, Identity = 4, Occupational = 5, Declaration = 6
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UnderwritingRequest(int? Revision = null, int? ApplicationRevision = null,
    int? Life = null, int? RelatedRevision = null, EvidenceCategory? Category = null, DateOnly? DueDate = null,
    int? Outcome = null, string? Reason = null, bool Consent = false, UnderwritingLoadingRow[]? Loadings = null,
    string? AssigneeUid = null, UnderwritingTermRow[]? Terms = null,
    string? FileName = null, string? MediaType = null, byte[]? Content = null);

public sealed record AssigneeOption(string Uid, string DisplayName);
public sealed record EvidenceAttachment(int Revision, int RelatedRevision, string FileName, string MediaType);
public sealed record EvidenceDownload(string FileName, string MediaType, byte[] Content);

public sealed record EvidenceItem(int Revision, int Life, int Category, DateOnly DueDate,
    string Reason, bool NeedsReview, int Reminders);

public sealed record UnderwritingLife(int Life, int Outcome, bool ManualReview, int? PendingApproval,
    bool CanApprove = false);

public sealed record UnderwritingHistory(int Revision, int Kind, int? Life, int? RelatedRevision,
    string? Reason, string ChangedBy, DateTimeOffset DateModified, int? Outcome, UnderwritingLoadingRow[] Loadings,
    UnderwritingTermRow[] Terms, string? Assignee);

public sealed record UnderwritingSummary(int Revision, int ApplicationRevision, bool Submitted, bool CanManage,
    bool CanClaim, bool CanWork, bool CanApprove, bool CanDecide, bool CanOffer, bool CanAccept, bool Accepted,
    string? AssignedTo, CombinedDecision? Decision, decimal? AnnualGbp, DateTimeOffset? ExpiresAt,
    UnderwritingLife[] Lives, EvidenceItem[] Evidence, UnderwritingHistory[] History)
{
    public int MaximumBytes => EvidenceFile.MaximumBytes;
    public bool CanRenew { get; init; }
    public bool CanReassign { get; init; }
    public AssigneeOption[] Assignees { get; init; } = [];
    public UnderwritingTermRow[] Terms { get; init; } = [];
    public EvidenceAttachment[] Attachments { get; init; } = [];
}
