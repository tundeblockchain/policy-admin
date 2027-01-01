namespace PolicyAdmin.Repository.Models;

// PostgreSQL stores stable integer codes. The service maps these to its life and assessment enums.
public sealed record ApplicationRevisionRow(int Revision, Guid? SubmissionId,
    ApplicationLifeRow[] Lives, string ChangedBy, DateTimeOffset DateModified);

public sealed record ApplicationLifeRow(int Life, SimulationAnswerRow[] Answers, bool Declaration, bool Consent,
    Guid? RuleVersionId, int? Outcome, int? Disposition, ApplicationMatchRow[] Matches);

public sealed record ApplicationMatchRow(string Code, int Outcome, string Reason);
