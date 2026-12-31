using System.Data;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.Service.Publications;

internal sealed class QuestionnairePublicationWorkflow(ApprovalWorkflow approvals)
{
    // These are product configuration approvals, distinct from underwriting decisions on a live application.
    private const string Transaction = nameof(ApprovalTransaction.ProductPublication);

    public QuestionnairePublicationDecision Submit(QuestionnairePublicationState state, string subject,
        QuestionnaireSubmission input)
    {
        if (!CanManage(state.Access, subject) ||
            AccessPolicy.AuthorizedActor(state.Access, subject, DemoApprovals.Submit) is null)
            return new(AccessOutcome.Forbidden);
        if (input.QuestionnaireVersionId == Guid.Empty || input.RuleVersionId == Guid.Empty)
            return new(AccessOutcome.Invalid);

        var pair = FindPair(state, input.QuestionnaireVersionId, input.RuleVersionId);
        if (pair is null)
            return new(AccessOutcome.Missing);

        // Rejections and withdrawals stay in the audit trail. Each subsequent attempt gets a fresh id.
        if (state.Rows.Any(row => row.RuleVersionId == input.RuleVersionId &&
            row.Status is not ("Rejected" or "Withdrawn")))
            return new(AccessOutcome.Conflict);

        return pair.Apply(approvals.Submit(new(state.Access, []), Guid.NewGuid(), subject,
            new(Transaction, pair.Description, null)));
    }

    public QuestionnairePublicationDecision Change(QuestionnairePublicationState state, string subject, Guid id,
        string operation, PublicationChange change)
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

        var actor = AccessPolicy.AuthorizedActor(state.Access, subject, ApprovalWorkflow.Permission(action.Value));
        var makerAction = action is ApprovalAction.Resubmit or ApprovalAction.Withdraw;
        if (actor is null || (makerAction && !CanManage(state.Access, subject)))
            return new(AccessOutcome.Forbidden);

        var row = state.Rows.SingleOrDefault(candidate => candidate.Id == id);
        if (row is null)
            return new(AccessOutcome.Missing);

        var pair = RequirePair(state, row);
        if (!makerAction && !pair.IsIndependent(actor, row))
            return new(AccessOutcome.Forbidden);

        var input = new ApprovalChange(change.Revision, change.Reason,
            action == ApprovalAction.Resubmit ? pair.Description : null);
        return pair.Apply(approvals.Change(new(state.Access, [pair.ForReview(row)]), subject,
            action.Value, input, allowReferredWithdrawal: true));
    }

    public QuestionnairePublicationItem Describe(QuestionnairePublicationState state, QuestionnairePublicationRow row,
        AuthorityActor viewer)
    {
        var pair = RequirePair(state, row);
        var actions = approvals.Describe(pair.ForReview(row), viewer);
        var checker = AccessPolicy.AuthorizedActor(state.Access, viewer.Subject, DemoApprovals.Approve);
        var review = actions.CanApprove && checker is not null && pair.IsIndependent(checker, row);
        var manager = CanManage(state.Access, viewer.Subject);
        return new(row.Id, row.Status, row.Maker, row.Checker, row.Revision, row.Reason, review, review, review,
            manager && (actions.CanWithdraw || actions.CanResubmit), manager && actions.CanResubmit,
            pair.Questionnaire, pair.RuleVersion);
    }

    private static bool CanManage(AccessSnapshot access, string subject) =>
        AccessPolicy.AuthorizedActor(access, subject, AccessPolicy.ProductsManage) is not null;

    private static Pair RequirePair(QuestionnairePublicationState state, QuestionnairePublicationRow row) =>
        FindPair(state, row.QuestionnaireVersionId, row.RuleVersionId)
        ?? throw new DataException("Questionnaire publication references an unavailable version.");

    private static Pair? FindPair(QuestionnairePublicationState state, Guid questionnaireId, Guid ruleId)
    {
        var form = state.Questionnaires.SingleOrDefault(q => q.QuestionnaireVersionId == questionnaireId);
        var rules = state.Rules.SingleOrDefault(r => r.RuleVersionId == ruleId &&
            r.QuestionnaireVersionId == questionnaireId);
        return form is null || rules is null ? null : new(form, rules);
    }

    private sealed record Pair(QuestionnaireRow Questionnaire, RuleVersionRow RuleVersion)
    {
        public string Description => $"Questionnaire {Questionnaire.QuestionnaireVersionId:D}, rules {RuleVersion.RuleVersionId:D}";

        // Version records are immutable. ChangedBy identifies the original author even if another user submits.
        public bool IsIndependent(ManagedUser actor, QuestionnairePublicationRow row) =>
            actor.Uid != row.MakerUid && DifferentAuthor(actor, row.Maker) &&
            DifferentAuthor(actor, Questionnaire.ChangedBy) && DifferentAuthor(actor, RuleVersion.ChangedBy);

        private static bool DifferentAuthor(ManagedUser user, string author) =>
            !string.IsNullOrWhiteSpace(author) &&
            !string.Equals(user.Username.Trim(), author.Trim(), StringComparison.OrdinalIgnoreCase);

        public ApprovalRow ForReview(QuestionnairePublicationRow row) =>
            new(row.Id, Transaction, Description, null, row.Status, row.MakerUid, row.Maker,
                row.Checker, row.Revision, row.Reason, row.ChangedBy, row.DateModified);

        public QuestionnairePublicationDecision Apply(ApprovalDecision decision)
        {
            if (decision.Write is not { } attempt)
                return new(decision.Outcome);

            // Approval publishes this exact pair atomically, without an intermediate approval-only state.
            var status = attempt.Status == "Approved" ? "Published" : attempt.Status;
            return new(decision.Outcome, new(Questionnaire.QuestionnaireVersionId, RuleVersion.RuleVersionId,
                attempt with { Status = status }));
        }
    }
}
