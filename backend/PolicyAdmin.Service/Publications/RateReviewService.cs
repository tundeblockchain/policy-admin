using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Publications;

internal sealed class RateReviewService(IPublicationRepository publications, IRateReviewRepository rates,
    DemoApprovals demo) : IRateReviewService
{
    private const int MaximumPageSize = 200;
    private const int ExportBatchRows = 25_000;

    public async Task<AccessResult<RateReviewPage>> FetchRatePageAsync(AccessActor actor, Guid id,
        PublicationRateFilter filter, int page, int pageSize, CancellationToken token)
    {
        if (page <= 0 || pageSize is <= 0 or > MaximumPageSize || (page - 1L) * pageSize > int.MaxValue)
            return new(AccessOutcome.Invalid);

        var result = await StartReviewAsync(actor, id, filter, (page - 1) * pageSize, pageSize, token);
        if (result.Data is not { } review)
            return new(result.Outcome);

        var query = review.Query;
        return new(AccessOutcome.Allowed, new(page, pageSize, review.Rows.Total, query.RateVersionId,
            query.PreviousRateVersionId, review.Rows.Rows.Select(RateComparison.FromRow).ToArray()));
    }

    public async Task<AccessResult<IAsyncEnumerable<RateComparison>>> ExportRatesAsync(AccessActor actor, Guid id,
        PublicationRateFilter filter, CancellationToken token, Guid? expectedPreviousRateVersionId = null)
    {
        var result = await StartReviewAsync(actor, id, filter, 0, ExportBatchRows, token, expectedPreviousRateVersionId);
        return result.Data is { } review
            ? new(AccessOutcome.Allowed, StreamRatesAsync(review, token))
            : new(result.Outcome);
    }

    private sealed record Review(PublicationRateQuery Query, PublicationRateRows Rows);

    private async Task<AccessResult<Review>> StartReviewAsync(AccessActor actor, Guid id,
        PublicationRateFilter filter, int skip, int take, CancellationToken token, Guid? expectedPreviousRateVersionId = null)
    {
        var profile = actor.Profile;
        if (profile.BrokerageId != null || !AccessPolicy.ConsistentScope(profile.Roles, null) ||
            !profile.Permissions.Contains(DemoApprovals.Fetch) ||
            !(profile.Permissions.Contains(DemoApprovals.Approve) || profile.Permissions.Contains(AccessPolicy.RatesManage)))
            return new(AccessOutcome.Forbidden);
        if (id == Guid.Empty || filter.Age < 0 || filter.TermYears <= 0 ||
            filter.BenefitCode?.Contains('\0') == true || filter.CoverBand?.Contains('\0') == true)
            return new(AccessOutcome.Invalid);

        try
        {
            var state = await publications.FetchPublicationStateAsync(token);
            var viewer = demo.Resolve(state.Access, actor.Subject);
            if (viewer is null || (!viewer.MayApprove.Contains(ApprovalTransaction.RateChange) &&
                AccessPolicy.AuthorizedActor(state.Access, actor.Subject, AccessPolicy.RatesManage) is null))
                return new(AccessOutcome.Forbidden);

            var request = state.Rows.SingleOrDefault(item => item.Id == id);
            if (request?.RateVersionId is not Guid versionId)
                return new(AccessOutcome.Missing);

            var current = state.Rates.SingleOrDefault(rate => rate.RateVersionId == versionId &&
                rate.ProductVersionId == request.ProductVersionId);
            if (current is null)
                return new(AccessOutcome.Missing);

            // Pin both immutable grids before reading any export batches.
            var previous = state.Rates.Where(rate => rate.ProductVersionId == current.ProductVersionId &&
                rate.Status == "Published" && rate.EffectiveFrom < current.EffectiveFrom)
                .MaxBy(rate => rate.EffectiveFrom);
            // An empty GUID pins the absence of an earlier published grid.
            if (expectedPreviousRateVersionId is Guid expected && expected != (previous?.RateVersionId ?? Guid.Empty))
                return new(AccessOutcome.Conflict);

            var query = new PublicationRateQuery(versionId, previous?.RateVersionId, filter, skip, take);
            var rows = await FetchBatchAsync(query, token);
            return new(AccessOutcome.Allowed, new(query, rows));
        }
        catch (Exception error) when (error is DbException or DataException or TimeoutException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }

    private async Task<PublicationRateRows> FetchBatchAsync(PublicationRateQuery query, CancellationToken token)
    {
        var batch = await rates.FetchPublicationRatesAsync(query, token);
        if (batch.Total is < 0 or > int.MaxValue ||
            batch.Rows.Length != Math.Clamp(batch.Total - query.Skip, 0, query.Take))
            throw new DataException("Incomplete rate review result.");

        return batch;
    }

    private async IAsyncEnumerable<RateComparison> StreamRatesAsync(Review review,
        [EnumeratorCancellation] CancellationToken token)
    {
        var (query, batch) = review;
        while (true)
        {
            foreach (var row in batch.Rows)
            {
                token.ThrowIfCancellationRequested();
                yield return RateComparison.FromRow(row);
            }

            var exported = query.Skip + batch.Rows.Length;
            if (exported == batch.Total)
                yield break;

            query = query with { Skip = exported };
            batch = await FetchBatchAsync(query, token);
            if (batch.Total != review.Rows.Total)
                throw new DataException("Rate review total changed.");
        }
    }
}
