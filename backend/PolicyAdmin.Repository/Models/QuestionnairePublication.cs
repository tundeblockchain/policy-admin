namespace PolicyAdmin.Repository.Models;

public sealed record QuestionnairePublicationState(AccessSnapshot Access, QuestionnairePublicationRow[] Rows,
    QuestionnaireRow[] Questionnaires, RuleVersionRow[] Rules);

public sealed record QuestionnairePublicationRow(Guid Id, Guid QuestionnaireVersionId, Guid RuleVersionId,
    string Status, string MakerUid, string Maker, string? Checker, long Revision, string? Reason,
    string ChangedBy, DateTime DateModified);

public sealed record QuestionnairePublicationDecision(AccessOutcome Outcome, QuestionnairePublicationWrite? Write = null);

public sealed record QuestionnairePublicationWrite(Guid QuestionnaireVersionId, Guid RuleVersionId, ApprovalWrite Attempt);
