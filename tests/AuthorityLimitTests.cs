using System.Net;
using System.Net.Http.Json;
using Dapper;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class AuthorityLimitTests
{
    private const string Route = "/api/admin/authority";
    private const string Queue = "/api/approvals";

    [Fact]
    public async Task LimitsAreAuditedAndRecheckedForPendingDecisions()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var login = await stack.CreateLogin();
        await stack.Grant();
        using var api = new Api(login, true);
        await api.Expect("/health/ready", HttpStatusCode.OK, true);
        using var admin = api.DemoClient("pas-admin");
        using var staff = api.DemoClient("pas-staff");
        async Task<AuthorityLimit> Read() =>
            Assert.Single((await admin.GetFromJsonAsync<AuthorityLimit[]>(Route))!);
        async Task<ApprovalItem> Pending() =>
            Assert.Single((await staff.GetFromJsonAsync<ApprovalItem[]>(Queue))!);
        async Task<HttpStatusCode> Save(AuthorityLimit row) =>
            (await admin.PutAsJsonAsync(Route, row)).StatusCode;

        var initial = await Read();
        Assert.Equal(new AuthorityLimit("pas-staff", 500000m, 100000m, 0), initial);
        var update = initial with { Claims = 100001m, Underwriting = 500000.00m };
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.PutAsJsonAsync(Route, update)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, await Save(update with { Uid = "pas-admin" }));
        Assert.Equal(HttpStatusCode.NotFound, await Save(update with { Uid = "pas-broker" }));
        Assert.Equal(HttpStatusCode.BadRequest, await Save(initial));
        Assert.Equal(HttpStatusCode.BadRequest, await Save(update with { Claims = -1 }));
        Assert.Equal(HttpStatusCode.BadRequest, await Save(update with { Underwriting = 0.001m }));

        var request = new ApprovalInput("ClaimPayment", "Synthetic payment", update.Claims);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync(Queue, request)).StatusCode);
        Assert.False((await Pending()).CanApprove);
        Assert.Equal(HttpStatusCode.NoContent, await Save(update));
        Assert.Equal(HttpStatusCode.Conflict, await Save(update));
        var pending = await Pending();
        Assert.True(pending.CanApprove);
        var saved = await Read();
        Assert.Equal(update with { Revision = saved.Revision }, saved);
        Assert.Equal(HttpStatusCode.NoContent, await Save(saved with { Claims = 0 }));
        var decision = await staff.PostAsJsonAsync($"{Queue}/{pending.Id}/approve", new { pending.Revision });
        Assert.Equal(HttpStatusCode.Conflict, decision.StatusCode);
        Assert.False((await Pending()).CanApprove);

        await using var db = await stack.Open();
        Assert.Equal(0, await db.QuerySingleAsync<int>("""
            SELECT count(*) FROM pas."Audit" WHERE "Field" = 'Underwriting'
            """));
        Assert.Equal(1, await db.QuerySingleAsync<int>("""
            SELECT count(*) FROM pas."AuthorityLimit_A"
            WHERE "Claims" = 100001 AND "ChangedBy" = 'admin@example.test'
            """));
        Assert.Equal(1, await db.QuerySingleAsync<int>("""
            SELECT count(*) FROM pas."Audit" WHERE "Field" = 'Claims'
            AND "Before"::numeric = 100000 AND "After"::numeric = 100001 AND "ChangedBy" = 'admin@example.test'
            """));
        var revision = await db.QuerySingleAsync<long>(
            """SELECT "Revision" FROM pas."Profile" WHERE "UID" = 'pas-staff' """);
        await db.ExecuteAsync("""CALL pas."Profile_d"('remove-staff', 'tester', 'pas-staff', @revision)""",
            new { revision });
        Assert.Equal(2, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."AuthorityLimit_A" """));
    }
}
