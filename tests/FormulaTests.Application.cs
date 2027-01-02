using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private sealed record DraftSummary(string ApplicationReference, string QuoteReference, DateTimeOffset ExpiresAt,
        DateOnly ProposedStartDate, int TermYears, decimal LifeCoverGbp, decimal AnnualGbp, string Frequency,
        string[] CustomerReferences);
    private sealed record FormAttempt(Guid Id, long Revision, RuleVersionRow RuleVersion);

    private static async Task VerifyApplicationAsync(HttpClient admin, HttpClient checker, HttpClient broker,
        Guid product)
    {
        var converted = Assert.Single(await HistoryAsync(admin), r => r.Status == "Converted");
        var path = $"/api/applications/{converted.ApplicationReference}/open";
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsync(path, null)).StatusCode);

        // Exercise the existing conversion before configuring the product questionnaire.
        const string roles = "/api/admin/roles";
        var directory = (await admin.GetFromJsonAsync<RoleList>(roles))!;
        foreach (var name in new[] { "Configurator", "Broker" })
        {
            var role = directory.Roles.Single(r => r.Name == name);
            var change = new RoleChange(name, name == "Configurator"
                ? [.. role.Permissions, "applications.manage", "medical.fetch", "underwriting.manage", "offers.accept",
                    "approvals.submit", "approvals.fetch", "approvals.approve"]
                : [.. role.Permissions, "applications.manage", "offers.accept"], role.Revision);
            (await admin.PutAsJsonAsync(roles, change)).EnsureSuccessStatusCode();
        }
        Assert.Equal(HttpStatusCode.NotFound, (await broker.PostAsync(path, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync(path, null)).StatusCode);
        var form = await PublishApplicationFormAsync(admin, checker, product);

        async Task<DraftSummary> OpenAsync()
        {
            using var response = await admin.PostAsync(path, null);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<DraftSummary>())!;
        }

        var before = DateTimeOffset.UtcNow;
        var drafts = await Task.WhenAll(OpenAsync(), OpenAsync());
        var resumed = await OpenAsync();
        Assert.InRange(resumed.ExpiresAt, before.AddDays(90).AddSeconds(-1), DateTimeOffset.UtcNow.AddDays(90));
        foreach (var draft in drafts.Append(resumed))
        {
            Assert.Equal(converted.ApplicationReference, draft.ApplicationReference);
            Assert.Equal(converted.Quote.Reference, draft.QuoteReference);
            Assert.Equal(converted.Quote.AnnualGbp, draft.AnnualGbp);
            Assert.Equal(converted.Input.ProposedStartDate, draft.ProposedStartDate);
            Assert.Equal(converted.Input.TermYears, draft.TermYears);
            Assert.Equal(converted.Input.LifeCoverGbp, draft.LifeCoverGbp);
            Assert.Equal(converted.Input.Frequency, draft.Frequency);
            Assert.Equal(converted.Input.FirstLife.CustomerReference, Assert.Single(draft.CustomerReferences));
            Assert.Equal(resumed.ExpiresAt, draft.ExpiresAt);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await broker.PostAsync(path, null)).StatusCode);
        await VerifyDisclosuresAsync(admin, checker, broker, product, form, resumed.ApplicationReference);
    }

    private static async Task<Guid> PublishApplicationFormAsync(HttpClient maker, HttpClient checker, Guid product,
        Guid? existing = null)
    {
        var route = $"/api/questionnaires/{product}";
        async Task<QuestionnaireCatalog> SaveAsync(string suffix, object input)
        {
            using var response = await maker.PostAsJsonAsync(route + suffix, input);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<QuestionnaireCatalog>())!;
        }

        var forms = existing.HasValue ? null : await SaveAsync("", new QuestionnaireInput([
            new("flag", 1, "Fictional review flag", "YesNo", true, [], null, null, null),
            new("choice", 2, "Fictional option", "SingleChoice", true, ["A", "B"], null, "flag", "Yes")
        ]));
        var questionnaireVersionId = existing ?? Assert.Single(forms!.Questionnaires).QuestionnaireVersionId;
        var rules = await SaveAsync("/rules", new RulesInput(questionnaireVersionId, [
            new("review", 1, "choice", "Equal", existing.HasValue ? "A" : "B",
                existing.HasValue ? "Postponed" : "Rated", "Fictional review"),
            new("standard", 2, "flag", "Equal", "No", "Accept", "Fictional standard case")
        ]));
        var ruleVersionId = rules.Rules.Single(r => r.Rules.Single(rule => rule.Code == "review").Outcome ==
            (existing.HasValue ? "Postponed" : "Rated")).RuleVersionId;
        await SaveAsync("/simulations", new SimulationInput(questionnaireVersionId, ruleVersionId,
            "Synthetic", [new("flag", 0, ["No"])]));
        const string queue = "/api/questionnaire-publications";
        var pair = new { questionnaireVersionId, ruleVersionId };
        (await maker.PostAsJsonAsync(queue, pair)).EnsureSuccessStatusCode();
        var pending = Assert.Single((await checker.GetFromJsonAsync<FormAttempt[]>(queue))!,
            a => a.RuleVersion.RuleVersionId == ruleVersionId);
        (await checker.PostAsJsonAsync($"{queue}/{pending.Id}/approve", new { pending.Revision }))
            .EnsureSuccessStatusCode();
        return questionnaireVersionId;
    }
}
