using System.Globalization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Policies;

internal static class PersonalRelationshipPolicy
{
    private static readonly Dictionary<string, string> Inverse = new(StringComparer.Ordinal)
    {
        ["Spouse"] = "Spouse", ["Partner"] = "Partner",
        ["Parent"] = "Child", ["Child"] = "Parent",
        ["Dependant"] = "DependsOn", ["DependsOn"] = "Dependant"
    };

    internal static bool IsValid(string reference, Guid? id, PersonalRelationshipInput input) =>
        !string.IsNullOrWhiteSpace(reference) && !reference.Contains('\0') &&
        !string.IsNullOrWhiteSpace(input.RelatedReference) && !input.RelatedReference.Contains('\0') &&
        reference != input.RelatedReference && input.Type is not null && Inverse.ContainsKey(input.Type) &&
        input.EffectiveFrom != default && !(input.EffectiveUntilExclusive <= input.EffectiveFrom) &&
        (id is null ? input.Revision is null : id != Guid.Empty && !string.IsNullOrWhiteSpace(input.Revision));

    internal static PersonalRelationshipView ViewFrom(PersonalRelationshipRow row, string source)
    {
        var forward = row.Reference == source;
        return new(row.Id, row.Revision.ToString(CultureInfo.InvariantCulture),
            forward ? row.RelatedReference : row.Reference, row.DisplayName,
            forward ? row.Type : Inverse[row.Type], row.EffectiveFrom, row.EffectiveUntilExclusive);
    }

    // Business periods are half-open. Adjacent periods do not overlap.
    private static bool Overlaps(PersonalRelationshipView existing, DateOnly starts, DateOnly? ends) =>
        !(existing.EffectiveUntilExclusive <= starts || ends <= existing.EffectiveFrom);

    internal static AccessResult<RelationshipWrite> PlanChange(string editor, string source, Guid? id,
        PersonalRelationshipInput input, RelationshipSnapshot snapshot, string? related)
    {
        if (snapshot.CurrentReference is null || related is null)
            return new(AccessOutcome.Missing);
        if (snapshot.CurrentReference != source || related != input.RelatedReference)
            return new(AccessOutcome.Conflict);

        var previous = snapshot.Rows.SingleOrDefault(row => row.Id == id);
        if (id.HasValue)
        {
            if (previous is null || ViewFrom(previous, source).RelatedReference != related)
                return new(AccessOutcome.Missing);
            if (previous.Revision.ToString(CultureInfo.InvariantCulture) != input.Revision)
                return new(AccessOutcome.Conflict);
        }

        var others = snapshot.Rows.Where(row => row.Id != id).Select(row => ViewFrom(row, source));
        if (others.Any(row => row.RelatedReference == related && row.Type == input.Type &&
            Overlaps(row, input.EffectiveFrom, input.EffectiveUntilExclusive)))
            return new(AccessOutcome.Conflict);

        var reverse = previous is not null && previous.Reference != source;
        return new(AccessOutcome.Allowed, new(id ?? Guid.NewGuid(), editor,
            previous?.Reference ?? source, previous?.RelatedReference ?? related,
            reverse ? Inverse[input.Type] : input.Type, input.EffectiveFrom, input.EffectiveUntilExclusive,
            previous?.Revision));
    }

    internal static bool ConflictsWithMerge(MergeState state, string survivor, string duplicate)
    {
        var kept = state.PersonalLinks.GetValueOrDefault(survivor, [])
            .Select(row => ViewFrom(row, survivor)).ToLookup(row => (row.RelatedReference, row.Type));
        foreach (var row in state.PersonalLinks.GetValueOrDefault(duplicate, []))
        {
            var moving = ViewFrom(row, duplicate);
            if (moving.RelatedReference == survivor || kept[(moving.RelatedReference, moving.Type)]
                .Any(link => Overlaps(link, moving.EffectiveFrom, moving.EffectiveUntilExclusive)))
                return true;
        }
        return false;
    }
}
