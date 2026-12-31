using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service.Publications;

internal sealed class PublicationWorkflow(ApprovalWorkflow approvals)
{
    public PublicationItem Describe(PublicationState state, PublicationRow row, AuthorityActor viewer)
    {
        var target = PublicationTarget.FromRow(state, row);
        var actions = approvals.Describe(target.ForReview(row), viewer);
        var reviewer = AccessPolicy.AuthorizedActor(state.Access, viewer.Subject, DemoApprovals.Approve);
        var independent = actions.CanApprove && IsIndependentReviewer(reviewer, row);
        var canApprove = independent && PublicationTimeline.PlanClosures(state, target) is not null;
        var manager = AccessPolicy.AuthorizedActor(state.Access, viewer.Subject, PublicationTarget.Permission(target.Kind)!);
        var canResubmit = actions.CanResubmit && manager != null && PublicationTimeline.IsWithinProduct(target);
        return new(row.Id, target.Kind, target.VersionId, row.ProductVersionId, target.Start, target.End, row.Status,
            row.Maker, row.Checker, row.Revision, row.Reason, canApprove, independent, independent,
            canResubmit, actions.CanWithdraw || actions.CanResubmit, target.Product, target.Rate);
    }

    public PublicationDecision Submit(PublicationState state, string subject, PublicationSubmission submission)
    {
        var permission = PublicationTarget.Permission(submission.Kind);
        if (permission is null || submission.VersionId == Guid.Empty)
            return new(AccessOutcome.Invalid);
        if (AccessPolicy.AuthorizedActor(state.Access, subject, DemoApprovals.Fetch) is null ||
            AccessPolicy.AuthorizedActor(state.Access, subject, permission) is null ||
            AccessPolicy.AuthorizedActor(state.Access, subject, DemoApprovals.Submit) is null)
            return new(AccessOutcome.Forbidden);

        var target = PublicationTarget.FindVersion(state, submission.Kind, submission.VersionId);
        if (target is null)
            return new(AccessOutcome.Missing);
        if (target.Status is not ("Draft" or "Rejected" or "Withdrawn") || !PublicationTimeline.IsWithinProduct(target))
            return new(AccessOutcome.Conflict);

        var input = new ApprovalInput(target.Transaction, target.Description, null);
        var decision = approvals.Submit(new(state.Access, []), Guid.NewGuid(), subject, input);
        return target.Apply(decision, state);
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
        if (user is null || AccessPolicy.AuthorizedActor(state.Access, subject, DemoApprovals.Fetch) is null)
            return new(AccessOutcome.Forbidden);

        var row = state.Rows.SingleOrDefault(item => item.Id == id);
        if (row is null)
            return new(AccessOutcome.Missing);
        if (action is not (ApprovalAction.Withdraw or ApprovalAction.Resubmit) && !IsIndependentReviewer(user, row))
            return new(AccessOutcome.Forbidden);

        var target = PublicationTarget.FromRow(state, row);
        var permission = PublicationTarget.Permission(target.Kind)!;
        if (action == ApprovalAction.Resubmit && AccessPolicy.AuthorizedActor(state.Access, subject, permission) is null)
            return new(AccessOutcome.Forbidden);
        if (action == ApprovalAction.Resubmit && !PublicationTimeline.IsWithinProduct(target))
            return new(AccessOutcome.Conflict);

        var input = new ApprovalChange(change.Revision, change.Reason,
            action == ApprovalAction.Resubmit ? target.Description : null);
        var decision = approvals.Change(new(state.Access, [target.ForReview(row)]), subject, action.Value, input,
            allowReferredWithdrawal: true);
        return target.Apply(decision, state);
    }

    private static bool IsIndependentReviewer(ManagedUser? user, PublicationRow row) =>
        user != null && user.Uid != row.MakerUid && !string.IsNullOrWhiteSpace(row.CreatedBy) &&
        !string.Equals(user.Username, row.CreatedBy, StringComparison.OrdinalIgnoreCase) &&
        !string.Equals(user.Username, row.Maker, StringComparison.OrdinalIgnoreCase);
}
