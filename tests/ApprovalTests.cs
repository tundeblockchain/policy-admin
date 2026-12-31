using System.Net;
using System.Net.Http.Json;
using Dapper;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class ApprovalTests
{
    private const string Queue = "/api/approvals";

    [Fact]
    public async Task IndependentApprovalRechecksGrantsLimitsAndRevision()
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
        using var broker = api.DemoClient("pas-broker");
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(Queue)).StatusCode);
        var payment = new ApprovalInput("ClaimPayment", "Synthetic payment", 500m);
        var lossy = payment with { Amount = 80000000000000.09m };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Queue, lossy)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.PostAsJsonAsync(Queue, payment)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Queue, payment with { Amount = null })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync(Queue, payment)).StatusCode);
        var first = Assert.Single((await admin.GetFromJsonAsync<ApprovalItem[]>(Queue))!);
        Assert.False(first.CanApprove);
        Assert.Equal("admin@example.test", first.Maker);
        Assert.Equal("Pending", first.Status);
        var review = $"{Queue}/{first.Id}/approve";
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.PostAsJsonAsync(review, new { first.Revision })).StatusCode);

        // Grant the maker both roles, proving denial is independent of permissions.
        const string users = "/api/admin/users";
        var maker = (await admin.GetFromJsonAsync<ManagedUser[]>(users))!.Single(u => u.Uid == "pas-admin");
        var change = new Assignment(maker.Uid, ["System Administrator", "Staff"], true, maker.Revision);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(users, change)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync(review, new { first.Revision })).StatusCode);
        foreach (var action in new[] { "reject", "refer" })
        {
            var self = await admin.PostAsJsonAsync($"{Queue}/{first.Id}/{action}",
                new { first.Revision, Reason = "Self-review" });
            Assert.Equal(HttpStatusCode.Forbidden, self.StatusCode);
        }
        var pending = Assert.Single((await staff.GetFromJsonAsync<ApprovalItem[]>(Queue))!);
        Assert.True(pending.CanApprove);

        var decision = new { first.Revision };
        var both = await Task.WhenAll(staff.PostAsJsonAsync(review, decision), staff.PostAsJsonAsync(review, decision));
        Assert.Single(both, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(both, response => response.StatusCode == HttpStatusCode.Conflict);
        var approved = Assert.Single((await staff.GetFromJsonAsync<ApprovalItem[]>(Queue))!);
        Assert.Equal("Approved", approved.Status);
        Assert.Equal("staff@example.test", approved.Checker);
        Assert.False(approved.CanApprove);

        await using var db = await stack.Open();
        Assert.Equal(1, await db.QuerySingleAsync<int>("""
            SELECT count(*) FROM pas."Approval" current_row
            JOIN pas."Approval_A" previous ON previous."ReplacedBy" = current_row."EventID"
            JOIN pas."Event" e ON e."EventID" = current_row."EventID"
            JOIN pas."Audit" a ON a."EventID" = e."EventID" AND a."Field" = 'Status'
            WHERE current_row."Id" = @id AND previous."Id" = @id
              AND previous."Description" = 'Synthetic payment' AND previous."Amount" = 500
              AND previous."ChangedBy" = 'admin@example.test' AND current_row."ChangedBy" = 'staff@example.test'
              AND a."Before" = 'Pending' AND a."After" = 'Approved'
              AND e."Actor" = current_row."ChangedBy" AND e."ProcessedAt" = current_row."DateModified"
            """, new { id = first.Id }));

        await CheckLimits(admin, staff);
        var person = (await admin.GetFromJsonAsync<ManagedUser[]>(users))!.Single(u => u.Uid == "pas-staff");
        var remove = new Assignment(person.Uid, [], true, person.Revision);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(users, remove)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync(Queue)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.PostAsJsonAsync(review, new { first.Revision })).StatusCode);
    }

    private static async Task CheckLimits(HttpClient admin, HttpClient staff)
    {
        foreach (var (transaction, amount, expected) in new (string, decimal?, bool)[]
        {
            ("UnderwritingDecision", 500000m, true),
            ("UnderwritingDecision", 500001m, false),
            ("ClaimDecision", 100001m, false),
            ("BackdatedPolicyChange", null, true)
        })
        {
            var input = new ApprovalInput(transaction, "Test decision", amount);
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync(Queue, input)).StatusCode);
            var item = (await staff.GetFromJsonAsync<ApprovalItem[]>(Queue))!.First();
            Assert.Equal(expected, item.CanApprove);
            var response = await staff.PostAsJsonAsync($"{Queue}/{item.Id}/approve", new { item.Revision });
            Assert.Equal(expected ? HttpStatusCode.NoContent : HttpStatusCode.Conflict, response.StatusCode);
        }
    }
}
