using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Service.Services;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class ApprovalMaximumTests
{
    [Fact]
    public async Task ConfiguredMaximumIsInclusiveAndRecheckedOnPendingRequests()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var login = await stack.CreateLogin();
        await stack.Grant();
        const string queue = "/api/approvals";
        var proposal = new ApprovalInput("ClaimPayment", "Synthetic payment", 120.25m);
        const string origin = "https://staff.example.test";
        using (var api = new Api(login, true, "120.250", origin))
        {
            await api.Expect("/health/ready", HttpStatusCode.OK, true);
            using var admin = api.DemoClient("pas-admin");
            admin.DefaultRequestHeaders.Add("Origin", origin);
            using var response = await admin.GetAsync(queue);
            Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
            var exposed = response.Headers.GetValues("Access-Control-Expose-Headers")
                .SelectMany(value => value.Split(',', StringSplitOptions.TrimEntries))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            Assert.Contains("Approval-Maximum-GBP", exposed);
            Assert.Contains("Content-Location", exposed);
            Assert.Equal("120.25", Assert.Single(response.Headers.GetValues("Approval-Maximum-GBP")));
            foreach (var amount in new[] { 0m, -1m, 1.001m, 120.26m })
            {
                var invalid = proposal with { Amount = amount };
                Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(queue, invalid)).StatusCode);
            }
            Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync(queue, proposal)).StatusCode);
            using var staff = api.DemoClient("pas-staff");
            Assert.True(Assert.Single((await staff.GetFromJsonAsync<ApprovalItem[]>(queue))!).CanApprove);
        }

        using var reduced = new Api(login, true, "120.24");
        await reduced.Expect("/health/ready", HttpStatusCode.OK, true);
        using var checker = reduced.DemoClient("pas-staff");
        var pending = Assert.Single((await checker.GetFromJsonAsync<ApprovalItem[]>(queue))!);
        Assert.Equal(proposal.Amount, pending.Amount);
        Assert.False(pending.CanApprove);
        var decision = await checker.PostAsJsonAsync($"{queue}/{pending.Id}/approve", new { pending.Revision });
        Assert.Equal(HttpStatusCode.Conflict, decision.StatusCode);
    }
}
