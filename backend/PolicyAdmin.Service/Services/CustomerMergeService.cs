using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Services;

internal sealed class CustomerMergeService(ICustomerMergeRepository repository) : ICustomerMergeService
{
    private static bool Pair(string survivor, string duplicate) =>
        survivor != duplicate && !string.IsNullOrWhiteSpace(survivor) && !string.IsNullOrWhiteSpace(duplicate)
        && !survivor.Any(char.IsControl) && !duplicate.Any(char.IsControl);

    public async Task<AccessResult<MergeComparison>> CompareCustomersAsync(AccessActor actor, string survivor, string duplicate,
        CancellationToken token)
    {
        if (!MergePolicy.Allowed(actor, true))
            return new(AccessOutcome.Forbidden);
        if (!Pair(survivor, duplicate))
            return new(AccessOutcome.Invalid);

        var state = await repository.FetchMergeStateAsync([survivor, duplicate], token);
        if (MergePolicy.Authorize(state, actor.Subject, true) is null)
            return new(AccessOutcome.Forbidden);

        return MergePolicy.Compare(state, survivor, duplicate);
    }

    public async Task<AccessResult<MergeReview[]>> FetchPendingMergesAsync(AccessActor actor, CancellationToken token)
    {
        if (!MergePolicy.Allowed(actor, false))
            return new(AccessOutcome.Forbidden);

        var state = await repository.FetchMergeStateAsync(null, token);
        var checker = MergePolicy.Authorize(state, actor.Subject, false);
        if (checker is null)
            return new(AccessOutcome.Forbidden);

        return new(AccessOutcome.Allowed, state.Proposals.Select(row =>
        {
            var comparison = MergePolicy.Current(state, row);
            return new MergeReview(MergePolicy.Token(row.Id), MergePolicy.Token(row.Revision),
                row.MakerName, comparison is not null && MergePolicy.Independent(checker, row),
                MergeFields.Choices(row), comparison);
        }).ToArray());
    }

    public Task<AccessOutcome> ProposeMergeAsync(AccessActor actor, MergeProposal proposal, CancellationToken token)
    {
        if (!MergePolicy.Allowed(actor, true))
            return Task.FromResult(AccessOutcome.Forbidden);
        var (survivor, duplicate, first, second, choices) = proposal;
        if (!Pair(survivor, duplicate) || choices is null)
            return Task.FromResult(AccessOutcome.Invalid);

        return repository.SaveMergeChangesAsync([survivor, duplicate], null, state =>
        {
            var maker = MergePolicy.Authorize(state, actor.Subject, true);
            if (maker is null)
                return new(AccessOutcome.Forbidden);

            var result = MergePolicy.Compare(state, survivor, duplicate);
            if (result.Data is not { } current)
                return new(result.Outcome);
            if (first != current.SurvivorRevision || second != current.DuplicateRevision)
                return new(AccessOutcome.Conflict);
            if (!MergeFields.Valid(current.Fields, choices))
                return new(AccessOutcome.Invalid);

            var selected = current.Fields.Where(field => choices[field] == MergeFields.Duplicate).ToArray();
            // The database assigns the proposal ID and revision from the new event.
            var row = new MergeRow(default, survivor, duplicate, state.Customers[survivor].Revision,
                state.Customers[duplicate].Revision, current.Fields, selected, maker.Uid, maker.Username,
                default, MergePolicy.Pending);
            return new(AccessOutcome.Allowed, new(maker.Uid, maker.Username, row, null, null));
        }, token);
    }

    public Task<AccessOutcome> RecordMergeDecisionAsync(AccessActor actor, long id, MergeDecision decision, bool approve,
        CancellationToken token)
    {
        if (!MergePolicy.Allowed(actor, false))
            return Task.FromResult(AccessOutcome.Forbidden);
        if ((!approve && string.IsNullOrWhiteSpace(decision.Reason)) || decision.Reason?.Any(char.IsControl) == true)
            return Task.FromResult(AccessOutcome.Invalid);

        return repository.SaveMergeChangesAsync(null, id, state =>
        {
            var checker = MergePolicy.Authorize(state, actor.Subject, false);
            if (checker is null)
                return new(AccessOutcome.Forbidden);
            if (state.Proposals.SingleOrDefault() is not { } row || row.Id != id)
                return new(AccessOutcome.Missing);
            if (!MergePolicy.Independent(checker, row))
                return new(AccessOutcome.Forbidden);
            if (decision.Revision != MergePolicy.Token(row.Revision) || MergePolicy.Current(state, row) is null)
                return new(AccessOutcome.Conflict);

            var status = approve ? MergePolicy.Approved : MergePolicy.Rejected;
            return new(AccessOutcome.Allowed, new(checker.Uid, checker.Username, row, status, decision.Reason?.Trim()));
        }, token);
    }
}
