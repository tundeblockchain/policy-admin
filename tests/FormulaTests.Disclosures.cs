using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private sealed record Snapshot(int Revision, bool CanViewAnswers, bool CanSubmit, bool ReadOnly,
        LifeAnswers[] Lives, Submission[] Submissions);
    private sealed record LifeAnswers(SimulationAnswerRow[] Answers, object[] Visible);
    private sealed record Submission(int Number, Assessment[] Assessments);
    private sealed record Assessment(string Outcome);

    private static async Task VerifyDisclosuresAsync(HttpClient admin, HttpClient checker, HttpClient broker,
        Guid product, Guid form, string reference)
    {
        var route = $"/api/applications/{reference}/disclosures/";
        async Task<Snapshot> SendAsync(string action, object input)
        {
            using var response = await admin.PostAsJsonAsync(route + action, input);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<Snapshot>())!;
        }

        using var denied = await broker.PostAsJsonAsync(route + "fetch", new { });
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        var draft = await SendAsync("fetch", new { });
        Assert.True(draft.CanViewAnswers);
        Assert.Single(Assert.Single(draft.Lives).Visible);
        var flag = new SimulationAnswerRow("flag", 0, ["Yes"]);
        var partial = new { draft.Revision, life = 1, answers = new[] { flag } };
        Assert.Equal(2, Assert.Single((await SendAsync("preview", partial)).Lives).Visible.Length);
        var saved = await SendAsync("save", partial);
        Assert.False(saved.CanSubmit);
        using var stale = await admin.PostAsJsonAsync(route + "save", partial);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        static object Complete(int revision, SimulationAnswerRow flag, string option, bool consented) =>
            new { revision, life = 1, declared = true, consented,
                answers = new[] { flag, new SimulationAnswerRow("choice", 0, [option]) } };
        var unsigned = await SendAsync("save", Complete(saved.Revision, flag, "B", false));
        using var blocked = await admin.PostAsJsonAsync(route + "submit", new { unsigned.Revision });
        Assert.Equal(HttpStatusCode.BadRequest, blocked.StatusCode);
        var ready = await SendAsync("save", Complete(unsigned.Revision, flag, "B", true));
        Assert.True(ready.CanSubmit);
        var submitted = await SendAsync("submit", new { ready.Revision });
        Assert.Equal("Rated", Assert.Single(Assert.Single(submitted.Submissions).Assessments).Outcome);
        var work = new Workbench(admin, reference);
        await work.RequestEvidenceAsync(broker);

        // The amendment uses newly published rules without rewriting the original decision.
        await PublishApplicationFormAsync(admin, checker, product, form);
        var amended = await SendAsync("save", Complete(submitted.Revision, flag, "A", true));
        var final = await SendAsync("submit", new { amended.Revision });
        Assert.Equal(["Rated", "Postponed"], final.Submissions.OrderBy(s => s.Number)
            .Select(s => Assert.Single(s.Assessments).Outcome).ToArray());
        await work.ReviewEvidenceAsync();
        await work.VerifyOverrideAsync(checker);

        // A subsequent standard case can be offered, but only explicit consent can accept it.
        var standard = await SendAsync("save", new
        {
            final.Revision, life = 1, declared = true, consented = true,
            answers = new[] { new SimulationAnswerRow("flag", 0, ["No"]) }
        });
        await SendAsync("submit", new { standard.Revision });
        await work.PresentOfferAsync(checker);

        const string roles = "/api/admin/roles";
        var role = (await admin.GetFromJsonAsync<RoleList>(roles))!.Roles.Single(r => r.Name == "Configurator");
        var revoke = new RoleChange(role.Name, [.. role.Permissions.Where(p => p != "medical.fetch")], role.Revision);
        (await admin.PutAsJsonAsync(roles, revoke)).EnsureSuccessStatusCode();
        var masked = await SendAsync("fetch", new { });
        Assert.False(masked.CanViewAnswers);
        Assert.Empty(Assert.Single(masked.Lives).Answers);
        Assert.Single(Assert.Single(masked.Lives).Visible);
        Assert.All(masked.Submissions, item => Assert.Empty(item.Assessments));
        await work.AcceptOfferAsync();
        var accepted = await SendAsync("fetch", new { });
        Assert.True(accepted.ReadOnly);
        using var altered = await admin.PostAsJsonAsync(route + "save", Complete(accepted.Revision, flag, "B", true));
        Assert.Equal(HttpStatusCode.Conflict, altered.StatusCode);
    }
}
