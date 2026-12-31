using System.Net;
using System.Net.Http.Json;
using Dapper;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class DecisionTests
{
    private const string Queue = "/api/approvals";

    private static async Task<ApprovalItem> Latest(HttpClient user) =>
        (await user.GetFromJsonAsync<ApprovalItem[]>(Queue))!.First();

    private static async Task<HttpStatusCode> Act(HttpClient user, ApprovalItem row, string action,
        string? reason = null, string? description = null, decimal? amount = null)
    {
        var input = new { row.Revision, reason, description, amount };
        using var response = await user.PostAsJsonAsync($"{Queue}/{row.Id}/{action}", input);
        return response.StatusCode;
    }

    [Fact]
    public async Task ReferralPreservesHistoryAndInvalidatesEarlierDecisions()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var login = await stack.CreateLogin();
        await stack.Grant();
        using var api = new Api(login, true);
        await api.Expect("/health/ready", HttpStatusCode.OK, true);
        using var maker = api.DemoClient("pas-admin");
        using var reviewer = api.DemoClient("pas-staff");
        var request = new ApprovalInput("ClaimPayment", "Synthetic initial payment", 300m);
        Assert.Equal(HttpStatusCode.NoContent, (await maker.PostAsJsonAsync(Queue, request)).StatusCode);
        var first = await Latest(reviewer);
        Assert.True(first.CanRefer && first.CanReject && !first.CanWithdraw);
        Assert.Equal(HttpStatusCode.Forbidden, await Act(reviewer, first, "withdraw"));
        Assert.Equal(HttpStatusCode.BadRequest, await Act(reviewer, first, "reject", "   "));
        Assert.Equal(HttpStatusCode.NoContent, await Act(reviewer, first, "refer", "Check amount"));
        var referred = await Latest(maker);
        Assert.Equal("Referred", referred.Status);
        Assert.Equal("Check amount", referred.Reason);
        Assert.True(referred.CanResubmit && !referred.CanWithdraw);
        Assert.Equal(HttpStatusCode.Forbidden, await Act(reviewer, referred, "resubmit", null, "Corrected", 250m));
        Assert.Equal(HttpStatusCode.BadRequest, await Act(maker, referred, "resubmit", null, "Corrected", 0.001m));
        Assert.Equal(HttpStatusCode.NoContent, await Act(maker, referred, "resubmit", "Revised", "Corrected", 250m));
        var revised = await Latest(reviewer);
        Assert.Equal(first.Id, revised.Id);
        Assert.Equal("Pending", revised.Status);
        Assert.Null(revised.Checker);
        Assert.Equal("Corrected", revised.Description);
        Assert.Equal(250m, revised.Amount);
        Assert.Equal(HttpStatusCode.Conflict, await Act(reviewer, first, "approve"));
        Assert.Equal(HttpStatusCode.NoContent, await Act(reviewer, revised, "reject", "  Duplicate  "));
        var rejected = await Latest(maker);
        Assert.Equal("Rejected", rejected.Status);
        Assert.Equal("Duplicate", rejected.Reason);
        Assert.Equal("staff@example.test", rejected.ChangedBy);
        Assert.False(rejected.CanWithdraw || rejected.CanResubmit);
        Assert.Equal(HttpStatusCode.Conflict, await Act(reviewer, rejected, "approve"));

        await using var db = await stack.Open();
        var events = await db.QueryAsync<string>("""
            SELECT prev."Status" || '>' || status."After" || ':' || reason."After" || ':' || e."Actor"
            FROM pas."Approval_A" prev
            JOIN pas."Event" e ON prev."ReplacedBy" = e."EventID"
            JOIN pas."Audit" status ON status."EventID" = e."EventID" AND status."Field" = 'Status'
            JOIN pas."Audit" reason ON reason."EventID" = e."EventID" AND reason."Field" = 'Reason'
            WHERE prev."Id" = @id AND status."Before" = prev."Status"
              AND reason."ChangedBy" = e."Actor" AND reason."DateModified" = e."ProcessedAt"
            ORDER BY e."EventID"
            """, new { first.Id });
        Assert.Equal(new[]
        {
            "Pending>Referred:Check amount:staff@example.test",
            "Referred>Pending:Revised:admin@example.test",
            "Pending>Rejected:Duplicate:staff@example.test"
        }, events);

        Assert.Equal(HttpStatusCode.NoContent, (await maker.PostAsJsonAsync(Queue, request)).StatusCode);
        var next = await Latest(maker);
        Assert.True(next.CanWithdraw);
        var outcomes = await Task.WhenAll(Act(maker, next, "withdraw", "Cancelled"),
            Act(reviewer, next, "reject", "Declined"));
        Assert.Single(outcomes, status => status == HttpStatusCode.NoContent);
        Assert.Single(outcomes, status => status == HttpStatusCode.Conflict);
        Assert.Equal(1, await db.QuerySingleAsync<int>(
            """SELECT count(*) FROM pas."Approval_A" WHERE "Id" = @id""", new { next.Id }));
    }
}
