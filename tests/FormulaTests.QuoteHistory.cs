using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Service.Quotations;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private sealed record SavedPremium(string Reference, decimal AnnualGbp, Breakdown? Breakdown);
    private sealed record SavedRevision(QuoteRequest Input, SavedPremium Quote, string Status,
        DateTimeOffset ExpiresAt, string? ParentReference, string? ApplicationReference, int Revision);

    private static async Task<SavedRevision[]> HistoryAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<SavedRevision[]>(Quotes))!;

    private static async Task<SavedRevision> ChangeAsync(HttpClient client, string reference, string action,
        QuoteRequest? input = null)
    {
        var path = $"{Quotes}/{reference}/{action}";
        using var response = input is null
            ? await client.PostAsync(path, null)
            : await client.PostAsJsonAsync(path, input);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SavedRevision>())!;
    }

    private static async Task VerifyQuickHistoryAsync(HttpClient staff, QuoteResponse first, QuoteResponse second)
    {
        var history = await HistoryAsync(staff);
        Assert.Equal(first.AnnualGbp, history.Single(r => r.Quote.Reference == first.Reference).Quote.AnnualGbp);
        Assert.Equal(second.AnnualGbp, history.Single(r => r.Quote.Reference == second.Reference).Quote.AnnualGbp);
        Assert.All(history, r => Assert.Null(r.Quote.Breakdown));
        // Numeric codes and combined enum names must never be accepted as action routes.
        foreach (var action in new[] { "accept", "convert", "1", "accept,convert", "unknown" })
        {
            using var denied = await staff.PostAsync($"{Quotes}/{first.Reference}/{action}", null);
            Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
        }
        var copy = await ChangeAsync(staff, first.Reference, "duplicate");
        Assert.Null(copy.Quote.Breakdown);
        Assert.NotEqual(first.Reference, copy.Quote.Reference);
        Assert.Equal(first.Reference, copy.ParentReference);
        Assert.Equal(1, copy.Revision);
        Assert.Equal(first.AnnualGbp, copy.Quote.AnnualGbp);
        var source = (await HistoryAsync(staff)).Single(r => r.Quote.Reference == first.Reference);
        Assert.Equal(history.Single(r => r.Quote.Reference == first.Reference), source);
        Assert.Equal(source.ExpiresAt, copy.ExpiresAt);
        await VerifyComparisonAsync(staff, first.Reference, second.Reference);
    }

    private static async Task VerifyQuoteRevisionsAsync(HttpClient admin, HttpClient broker,
        QuoteRequest full, string reference)
    {
        // The broker owns exactly one quick quote. No internal or linked records can cross scopes.
        var own = Assert.Single(await HistoryAsync(broker));
        Assert.Equal("Quick", own.Input.Kind);
        Assert.Null(own.Quote.Breakdown);
        using var hidden = await broker.PostAsync($"{Quotes}/{reference}/duplicate", null);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        using var mixed = await broker.GetAsync(ComparePath(own.Quote.Reference, reference));
        Assert.Equal(HttpStatusCode.BadRequest, mixed.StatusCode);
        using var premature = await admin.PostAsync($"{Quotes}/{reference}/convert", null);
        Assert.Equal(HttpStatusCode.BadRequest, premature.StatusCode);
        var original = (await HistoryAsync(admin)).Single(r => r.Quote.Reference == reference);
        Assert.Equal("Calculated", original.Status);
        Assert.Equal(full, original.Input);
        Assert.Null(original.ApplicationReference);

        // Crossing the inclusive £250,000 threshold must leave the original band A rate intact.
        var changed = full with { LifeCoverGbp = 250001m };
        var revision = await ChangeAsync(admin, reference, "revise", changed);
        Assert.Equal(reference, revision.ParentReference);
        Assert.Equal(original.Revision + 1, revision.Revision);
        Assert.NotEqual(reference, revision.Quote.Reference);
        Assert.Equal(changed, revision.Input);
        Assert.Equal("B", revision.Quote.Breakdown!.Benefits.Single(b => b.BenefitCode == "Life").CoverBand);
        using var stale = await admin.PostAsync($"{Quotes}/{reference}/accept", null);
        Assert.Equal(HttpStatusCode.BadRequest, stale.StatusCode);
        var previous = (await HistoryAsync(admin)).Single(r => r.Quote.Reference == reference);
        Assert.Equal("Superseded", previous.Status);
        Assert.Equal(original.Input, previous.Input);
        Assert.Equal(original.Quote.AnnualGbp, previous.Quote.AnnualGbp);
        Assert.Equal(original.ExpiresAt, previous.ExpiresAt);
        Assert.Equal(original.Quote.Breakdown!.Benefits, previous.Quote.Breakdown!.Benefits);
        await VerifyConversionAsync(admin, revision);
    }

    private static async Task VerifyConversionAsync(HttpClient admin, SavedRevision revision)
    {
        var reference = revision.Quote.Reference;
        var accepted = await ChangeAsync(admin, reference, "accept");
        Assert.Equal("Accepted", accepted.Status);
        Assert.Equal(revision.ExpiresAt, accepted.ExpiresAt);
        var path = $"{Quotes}/{reference}/convert";
        // Two submissions for the same revision must create only one application.
        var responses = await Task.WhenAll(admin.PostAsync(path, null), admin.PostAsync(path, null));
        using var success = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        using var rejected = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.BadRequest);
        var result = (await success.Content.ReadFromJsonAsync<SavedRevision>())!;
        Assert.False(string.IsNullOrWhiteSpace(result.ApplicationReference));
        var stored = (await HistoryAsync(admin)).Single(r => r.Quote.Reference == reference);
        Assert.Equal("Converted", stored.Status);
        Assert.Equal(result.ApplicationReference, stored.ApplicationReference);
        Assert.Equal(revision.Input, stored.Input);
        Assert.Equal(revision.Quote.AnnualGbp, stored.Quote.AnnualGbp);
    }
}
