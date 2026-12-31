namespace PolicyAdmin.Repository.Models;

public sealed record PersonalRelationshipRow(Guid Id, string Reference, string RelatedReference,
    string DisplayName, string Type, DateOnly EffectiveFrom, DateOnly? EffectiveUntilExclusive, long Revision);

public sealed record RelationshipSnapshot(string? CurrentReference, PersonalRelationshipRow[] Rows);

public sealed record PersonalRelationshipInput(string RelatedReference, string Type, DateOnly EffectiveFrom,
    DateOnly? EffectiveUntilExclusive, string? Revision = null);

public sealed record PersonalRelationshipView(Guid Id, string Revision, string RelatedReference,
    string DisplayName, string Type, DateOnly EffectiveFrom, DateOnly? EffectiveUntilExclusive);

public sealed record RelationshipWrite(Guid Id, string Actor, string Reference, string RelatedReference,
    string Type, DateOnly EffectiveFrom, DateOnly? EffectiveUntilExclusive, long? ExpectedRevision);
