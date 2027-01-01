namespace PolicyAdmin.Repository.Models;

public sealed record PublicationState(AccessSnapshot Access, PublicationRow[] Rows,
    ProductVersion[] Products, RateVersionSummary[] Rates)
{
    public FormulaPublicationRow[] FormulaRows { get; init; } = [];
    public FormulaVersion[] Formulas { get; init; } = [];
    public Guid[] SimulatedFormulaIds { get; init; } = [];
}

public sealed record PublicationRow(Guid Id, Guid ProductVersionId, Guid? RateVersionId, string Status,
    string MakerUid, string Maker, string? Checker, long Revision, string? Reason,
    string ChangedBy, DateTime DateModified, string CreatedBy);

public sealed record PublicationDecision(AccessOutcome Outcome, PublicationWrite? Write = null,
    PublicationClosure[]? Predecessors = null)
{
    public FormulaPublicationWrite? FormulaWrite { get; init; }
    public FormulaPublicationWrite? FormulaClosure { get; init; }
}

public sealed record PublicationClosure(Guid Id, long Revision, DateOnly EffectiveTo);

public sealed record PublicationWrite(Guid Id, Guid ProductVersionId, Guid? RateVersionId,
    string Status, long? Revision, string ActorUid, string ActorName, string? Reason,
    string? Checker = null, string? CheckerUid = null, DateOnly? EffectiveTo = null);
