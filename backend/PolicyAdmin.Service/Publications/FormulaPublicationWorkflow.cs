using System.Data;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service.Publications;

internal sealed class FormulaPublicationWorkflow(ApprovalWorkflow approvals)
{
    private const string Transaction = nameof(ApprovalTransaction.RateChange);

    public PublicationDecision Submit(PublicationState state, string subject, FormulaSubmission input)
    {
        if (!CanManage(state, subject) ||
            AccessPolicy.AuthorizedActor(state.Access, subject, DemoApprovals.Submit) is null)
            return new(AccessOutcome.Forbidden);
        if (input.FormulaVersionId == Guid.Empty || input.EffectiveFrom == default ||
            input.EffectiveTo <= input.EffectiveFrom || input.EffectiveFrom == DateOnly.MaxValue ||
            input.EffectiveTo == DateOnly.MaxValue)
            return new(AccessOutcome.Invalid);

        var formula = state.Formulas.SingleOrDefault(f => f.FormulaVersionId == input.FormulaVersionId);
        if (formula is null)
            return new(AccessOutcome.Missing);

        var period = new FormulaPeriod(formula, input.EffectiveFrom, input.EffectiveTo, "Pending");
        if (!CanPublish(state, period, out _) || state.FormulaRows.Any(row =>
            row.FormulaVersionId == input.FormulaVersionId && row.Status is not ("Rejected" or "Withdrawn")))
            return new(AccessOutcome.Conflict);

        var request = new ApprovalInput(Transaction, $"Formula {input.FormulaVersionId:D}", null);
        return Apply(period, approvals.Submit(new(state.Access, []), Guid.NewGuid(), subject, request), null);
    }

    public PublicationDecision Change(PublicationState state, string subject, Guid id, string operation,
        PublicationChange change)
    {
        ApprovalAction? action = operation switch
        {
            "approve" => ApprovalAction.Approve,
            "reject" => ApprovalAction.Reject,
            "refer" => ApprovalAction.Refer,
            "withdraw" => ApprovalAction.Withdraw,
            "resubmit" => ApprovalAction.Resubmit,
            _ => null
        };
        if (action is null || id == Guid.Empty)
            return new(AccessOutcome.Invalid);

        var user = AccessPolicy.AuthorizedActor(state.Access, subject, ApprovalWorkflow.Permission(action.Value));
        if (user is null)
            return new(AccessOutcome.Forbidden);
        var row = state.FormulaRows.SingleOrDefault(item => item.Id == id);
        if (row is null)
            return new(AccessOutcome.Missing);
        var makerAction = action is ApprovalAction.Withdraw or ApprovalAction.Resubmit;
        if (makerAction ? !CanManage(state, subject) : !IsIndependent(user, row))
            return new(AccessOutcome.Forbidden);

        var review = ForReview(row);
        var input = new ApprovalChange(change.Revision, change.Reason,
            action == ApprovalAction.Resubmit ? review.Description : null);
        var decision = approvals.Change(new(state.Access, [review]), subject, action.Value, input,
            allowReferredWithdrawal: true);
        if (decision.Write is null)
            return new(decision.Outcome);

        // Another approval may have shortened the product period while this proposal was pending.
        var period = GetPeriod(state, row);
        FormulaPublicationRow? previous = null;
        if (action is ApprovalAction.Approve or ApprovalAction.Resubmit && !CanPublish(state, period, out previous))
            return new(AccessOutcome.Conflict);

        return Apply(period, decision, previous);
    }

    public FormulaPublicationItem Describe(PublicationState state, FormulaPublicationRow row, AuthorityActor viewer)
    {
        var period = GetPeriod(state, row);
        var actions = approvals.Describe(ForReview(row), viewer);
        var user = AccessPolicy.AuthorizedActor(state.Access, viewer.Subject, DemoApprovals.Approve);
        var reviewer = actions.CanApprove && user is not null && IsIndependent(user, row);
        var manager = CanManage(state, viewer.Subject);
        var eligible = (reviewer || actions.CanResubmit) && CanPublish(state, period, out _);
        return new(row.Id, row.FormulaVersionId, row.ProductVersionId, row.EffectiveFrom, row.EffectiveTo,
            row.Status, row.Maker, row.Checker, row.Revision, row.Reason, reviewer && eligible, reviewer, reviewer,
            manager && actions.CanResubmit && eligible, manager && (actions.CanWithdraw || actions.CanResubmit),
            FormulaReview.FromVersion(period.Formula));
    }

    private static FormulaPeriod GetPeriod(PublicationState state, FormulaPublicationRow row) =>
        new(state.Formulas.SingleOrDefault(f => f.FormulaVersionId == row.FormulaVersionId &&
            f.ProductVersionId == row.ProductVersionId) ?? throw new DataException("Missing publication subject."),
            row.EffectiveFrom, row.EffectiveTo, row.Status);

    private static bool CanManage(PublicationState state, string subject) =>
        AccessPolicy.AuthorizedActor(state.Access, subject, AccessPolicy.RatesManage) is not null;

    private static bool IsIndependent(ManagedUser user, FormulaPublicationRow row) =>
        user.Uid != row.MakerUid && !string.IsNullOrWhiteSpace(row.CreatedBy) &&
        !string.Equals(user.Username.Trim(), row.CreatedBy.Trim(), StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(user.Username.Trim(), row.Maker.Trim(), StringComparison.OrdinalIgnoreCase);

    private static ApprovalRow ForReview(FormulaPublicationRow row) =>
        new(row.Id, Transaction, $"Formula {row.FormulaVersionId:D}", null, row.Status, row.MakerUid,
            row.Maker, row.Checker, row.Revision, row.Reason, row.ChangedBy, row.DateModified);

    private static bool CanPublish(PublicationState state, FormulaPeriod period, out FormulaPublicationRow? previous)
    {
        previous = null;
        var product = state.Products.SingleOrDefault(p => p.ProductVersionId == period.Formula.ProductVersionId);
        return product is { Status: "Published" } && product.EffectiveFrom <= period.EffectiveFrom &&
            (product.EffectiveTo is null || period.EffectiveTo <= product.EffectiveTo) &&
            state.SimulatedFormulaIds.Contains(period.Formula.FormulaVersionId) &&
            FormulaTimeline.TryFindPredecessor(state, product.ProductVersionId, period.EffectiveFrom,
                period.EffectiveTo, out previous);
    }

    private static PublicationDecision Apply(FormulaPeriod period, ApprovalDecision decision,
        FormulaPublicationRow? previous)
    {
        if (decision.Write is not { } write)
            return new(decision.Outcome);

        var publish = write.Status == "Approved";
        return new(AccessOutcome.Allowed)
        {
            FormulaWrite = new(write.Id, period.Formula.FormulaVersionId, period.EffectiveFrom, period.EffectiveTo,
                publish ? "Published" : write.Status, write.ActorUid, write.ActorName, write.Reason,
                write.CheckerUid, write.CheckerName, write.Revision),
            FormulaClosure = publish
                ? FormulaTimeline.Close(previous, period.EffectiveFrom, write, formulaSuccessorId: write.Id) : null
        };
    }
}
