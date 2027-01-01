using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Quotations;

internal sealed record VisibleQuote(StoredQuote Saved, QuoteRevision Revision, bool InputsUnchanged);

internal static class QuoteRegister
{
    internal static async Task<VisibleQuote[]> FetchVisibleAsync(AccessActor actor, QuoteAccess access,
        PublicationState state, IQuoteTransaction tx, TimeProvider time, string? customerReference = null,
        string? applicationReference = null)
    {
        var full = QuoteAccess.Resolve(state.Access, actor, true);
        var scope = access.QuoteScope;
        var saved = (await tx.FetchQuotesAsync(scope)).Where(q =>
            (scope.BrokerageId is null || q.Quote.BrokerageId == scope.BrokerageId) &&
            (scope.AssignedSubject is null || q.Quote.AssignedSubject == scope.AssignedSubject)).ToArray();

        // Check both lives but avoid locking unrelated customers when opening one application or Customer 360.
        var matching = customerReference is null ? saved : saved.Where(s =>
            s.Quote.FirstCustomerReference == customerReference || s.Quote.SecondCustomerReference == customerReference)
            .ToArray();
        if (applicationReference is not null)
            matching = matching.Where(s => s.Actions.Any(a => a.ApplicationReference == applicationReference &&
                a.ReadAction() == QuoteStatus.Converted)).ToArray();
        var customers = new Dictionary<string, DateOnly>(StringComparer.Ordinal);
        if (full?.Scope is { } customerScope)
        {
            // Read each linked life once. All transactions acquire customer locks in reference order.
            var keys = matching.SelectMany(q => new[] { q.Quote.FirstCustomerReference, q.Quote.SecondCustomerReference });
            foreach (var key in keys.OfType<string>().Distinct().Order(StringComparer.Ordinal))
            {
                var customer = await tx.FetchCustomerAsync(customerScope, key);
                if (customer?.Reference == key)
                    customers.Add(key, customer.Details.Personal.DateOfBirth);
            }
        }

        var visible = matching.Where(s => CanRead(s.Quote, customers)).ToDictionary(s => s.Quote.QuoteId);
        var lineage = saved.ToDictionary(s => s.Quote.QuoteId);
        var replaced = saved.Where(s => s.ReadRelation() is QuoteRelation.Revision or QuoteRelation.Reprice).Select(s => s.ParentId).ToHashSet();
        var now = time.GetUtcNow();

        return visible.Values.Select(s =>
        {
            var row = s.Quote;
            var expires = s.ExpiresAt ?? QuoteValidity.CalculateExpiry(s.PricedAt);
            var unchanged = (row.FirstCustomerReference is not { } first || customers[first] == row.FirstBirthDate) &&
                (row.SecondCustomerReference is not { } second || customers[second] == row.SecondBirthDate);
            var status = Status(s, expires, now, replaced.Contains(row.QuoteId), unchanged);
            var application = s.Actions.SingleOrDefault(a => a.ReadAction() == QuoteStatus.Converted)?.ApplicationReference;
            var parent = s.ParentId is { } id ? visible.GetValueOrDefault(id)?.Quote.Reference : null;
            var revision = new QuoteRevision(QuoteArchive.ReadInput(s),
                QuoteArchive.ReadPrice(s, access.ShowBreakdown, state), status, expires, parent, application,
                RevisionNumber(s, lineage));
            return new VisibleQuote(s, revision, unchanged);
        }).ToArray();
    }

    private static bool CanRead(QuoteRow row, Dictionary<string, DateOnly> customers)
    {
        if (row.FirstCustomerReference is not { } first)
            return row.SecondCustomerReference is null;

        return customers.ContainsKey(first) && (row.SecondBirthDate is null ||
            row.SecondCustomerReference is { } second && customers.ContainsKey(second));
    }

    private static int RevisionNumber(StoredQuote saved, Dictionary<Guid, StoredQuote> visible)
    {
        var revision = 1;
        while (saved.ReadRelation() is QuoteRelation.Revision or QuoteRelation.Reprice && saved.ParentId is { } id &&
            visible.TryGetValue(id, out var parent))
        {
            saved = parent;
            revision++;
        }
        return revision;
    }

    private static QuoteStatus Status(StoredQuote saved, DateTimeOffset expires, DateTimeOffset now, bool replaced,
        bool unchanged)
    {
        if (saved.Actions.Any(a => a.ReadAction() == QuoteStatus.Converted))
            return QuoteStatus.Converted;
        if (replaced)
            return QuoteStatus.Superseded;

        var row = saved.Quote;
        var accepted = saved.Actions.Any(a => a.ReadAction() == QuoteStatus.Accepted);
        var validity = QuoteValidity.EvaluateRevision(expires, now, unchanged, row.FirstCustomerReference != null, accepted);
        if (validity.RequiresRepricing)
            return QuoteStatus.Expired;

        return validity.EligibleForConversion ? QuoteStatus.Accepted : QuoteStatus.Calculated;
    }
}
