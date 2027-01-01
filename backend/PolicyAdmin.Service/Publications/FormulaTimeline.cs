using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Publications;

// Publication dates belong to the approval decision. The simulator's saved formula stays immutable.
internal sealed record FormulaPeriod(FormulaVersion Formula, DateOnly EffectiveFrom, DateOnly? EffectiveTo,
    string Status);

internal static class FormulaTimeline
{
    // Only one earlier, open-ended publication can be shortened. Never erase a scheduled period.
    internal static bool TryFindPredecessor(PublicationState state, Guid productVersionId, DateOnly start,
        DateOnly? end, out FormulaPublicationRow? previous)
    {
        previous = null;
        foreach (var row in state.FormulaRows)
        {
            if (row.Status != "Published" || row.ProductVersionId != productVersionId ||
                row.EffectiveTo <= start || end <= row.EffectiveFrom)
                continue;

            if (previous is not null || row.EffectiveTo is not null || row.EffectiveFrom >= start)
                return false;

            previous = row;
        }
        return true;
    }

    internal static FormulaPublicationWrite? Close(FormulaPublicationRow? previous, DateOnly end,
        ApprovalWrite actor, Guid? productClosureId = null, Guid? formulaSuccessorId = null) =>
        previous is null ? null : new(previous.Id, previous.FormulaVersionId, previous.EffectiveFrom, end,
            previous.Status, actor.ActorUid, actor.ActorName, previous.Reason, null, previous.Checker,
            previous.Revision, productClosureId, formulaSuccessorId);

    public static FormulaPeriod? SelectFormulaPeriod(IEnumerable<FormulaPeriod> periods, Guid productVersionId,
        DateOnly proposedStartDate)
    {
        FormulaPeriod? selected = null;
        foreach (var period in periods)
        {
            if (period.Status != "Published" || period.Formula.ProductVersionId != productVersionId ||
                proposedStartDate < period.EffectiveFrom || proposedStartDate >= period.EffectiveTo)
                continue;

            // Overlapping publications make pricing ambiguous regardless of the order returned by storage.
            if (selected is not null)
                return null;

            selected = period;
        }

        return selected;
    }
}
