using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private const string QueuePath = "/api/applications/underwriting/queue";

    private static async Task VerifyRestrictedQueueAsync(HttpClient client)
    {
        using var denied = await client.PostAsJsonAsync(QueuePath, new { });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    private static async Task VerifyWorkItemAsync(HttpClient client, string reference, int evidenceCount, bool pending)
    {
        using var response = await client.PostAsJsonAsync(QueuePath, new { page = 1 });
        response.EnsureSuccessStatusCode();
        var queue = await response.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(queue.GetProperty("items").EnumerateArray(),
            row => row.GetProperty("applicationReference").GetString() == reference);
        Assert.Equal(evidenceCount, item.GetProperty("evidenceCount").GetInt32());
        Assert.Equal(pending, item.GetProperty("pendingApproval").GetBoolean());
        Assert.True(item.GetProperty("mine").GetBoolean());

        // Keep the summary free of internal identifiers, medical answers and free-text reasons.
        string[] allowed = ["quoteReference", "applicationReference", "assignedTo", "mine", "evidenceCount",
            "overdueCount", "pendingApproval", "completed", "review", "decision", "accepted", "offered"];
        Assert.All(item.EnumerateObject(), field => Assert.Contains(field.Name, allowed));
    }
}
