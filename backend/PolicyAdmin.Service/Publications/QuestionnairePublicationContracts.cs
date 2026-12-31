using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Publications;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestionnaireSubmission(Guid QuestionnaireVersionId, Guid RuleVersionId);

// Reviewers inspect exactly what will publish. Simulation answers are deliberately excluded.
public sealed record QuestionnairePublicationItem(Guid Id, string Status, string Maker, string? Checker,
    long Revision, string? Reason, bool CanApprove, bool CanReject, bool CanRefer, bool CanWithdraw,
    bool CanResubmit, QuestionnaireRow Questionnaire, RuleVersionRow RuleVersion);
