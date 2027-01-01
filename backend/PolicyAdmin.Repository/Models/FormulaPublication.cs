namespace PolicyAdmin.Repository.Models;

public sealed record FormulaPublicationRow(Guid Id, Guid ProductVersionId, Guid FormulaVersionId,
    DateOnly EffectiveFrom, DateOnly? EffectiveTo, string Status, string MakerUid, string Maker,
    string? Checker, string? Reason, string CreatedBy, string ChangedBy, DateTime DateModified, long Revision);

public sealed record FormulaPublicationWrite(Guid Id, Guid FormulaVersionId, DateOnly EffectiveFrom,
    DateOnly? EffectiveTo, string Status, string ActorUid, string ActorName, string? Reason, string? CheckerUid,
    string? Checker, long? Revision, Guid? ProductClosureId = null, Guid? FormulaSuccessorId = null);
