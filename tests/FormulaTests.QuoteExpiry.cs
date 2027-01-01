using System.Net;
using System.Net.Http.Json;
using Dapper;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private static string ComparePath(string first, string second) =>
        $"{Quotes}?references={first}&references={second}";

    private static async Task VerifyComparisonAsync(HttpClient staff, string first, string second)
    {
        // Both directions must follow the requested columns regardless of database order.
        foreach (var (left, right) in new[] { (first, second), (second, first) })
        {
            var rows = (await staff.GetFromJsonAsync<SavedRevision[]>(ComparePath(left, right)))!;
            Assert.Equal(new[] { left, right }, rows.Select(r => r.Quote.Reference));
            Assert.All(rows, r => Assert.Null(r.Quote.Breakdown));
        }
        using var repeated = await staff.GetAsync(ComparePath(first, first));
        Assert.Equal(HttpStatusCode.BadRequest, repeated.StatusCode);
    }

    private static async Task VerifyExpiryAsync(Database stack, HttpClient admin)
    {
        var source = Assert.Single(await HistoryAsync(admin), r => r.Input.Kind == "Full" && r.Status == "Calculated");
        var reference = source.Quote.Reference;
        var accepted = await ChangeAsync(admin, reference, "accept");
        Assert.Equal("Accepted", accepted.Status);

        // Shift only this synthetic revision in the disposable container. No wall-clock sleeps.
        await using var db = await stack.Open();
        const string expire = """
            UPDATE pas."QuoteRevision" AS r SET "ExpiresAt" = now() - interval '1 day'
            FROM pas."Quotation" AS q WHERE q."QuoteId" = r."QuoteId" AND q."Reference" = @reference
            """;
        Assert.Equal(1, await db.ExecuteAsync(expire, new { reference }));
        var expired = (await HistoryAsync(admin)).Single(r => r.Quote.Reference == reference);
        Assert.Equal("Expired", expired.Status);
        using var denied = await admin.PostAsync($"{Quotes}/{reference}/convert", null);
        Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);

        var replacement = await ChangeAsync(admin, reference, "reprice");
        Assert.Equal("Calculated", replacement.Status);
        Assert.Null(replacement.ApplicationReference);
        Assert.Equal(reference, replacement.ParentReference);
        Assert.Equal(source.Revision + 1, replacement.Revision);
        Assert.NotEqual(reference, replacement.Quote.Reference);
        Assert.Equal(expired.Input, replacement.Input);
        Assert.True(replacement.ExpiresAt > expired.ExpiresAt);
        var preserved = (await HistoryAsync(admin)).Single(r => r.Quote.Reference == reference);
        Assert.Null(preserved.ApplicationReference);
        Assert.Equal(expired.Quote.AnnualGbp, preserved.Quote.AnnualGbp);
        Assert.Equal(expired.ExpiresAt, preserved.ExpiresAt);
    }
}
