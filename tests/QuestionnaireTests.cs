using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class QuestionnaireTests
{
    [Fact]
    public async Task RetainsVersionedAnswersAndOnlyMatchesVisibleRules()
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
        const string users = "/api/admin/users";
        var user = (await admin.GetFromJsonAsync<ManagedUser[]>(users))!.Single(u => u.Uid == "pas-staff");
        var role = new RoleChange("Configuration", ["products.manage"], null);
        (await admin.PostAsJsonAsync("/api/admin/roles", role)).EnsureSuccessStatusCode();
        var assignment = new Assignment(user.Uid, ["Staff", "Configuration"], true, user.Revision);
        (await admin.PutAsJsonAsync(users, assignment)).EnsureSuccessStatusCode();

        var draft = ProductDraft.CreateDefaults() with
        {
            EffectiveFrom = new DateOnly(2030, 1, 1), CoverBands = ["A"],
            MinimumCriticalIllnessGbp = 1000m, MaximumCriticalIllnessGbp = 50000m
        };
        using var product = await staff.PostAsJsonAsync("/api/product-versions", draft);
        product.EnsureSuccessStatusCode();
        var productId = (await product.Content.ReadFromJsonAsync<ProductVersion>())!.ProductVersionId;
        var route = $"/api/questionnaires/{productId}";
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(route)).StatusCode);

        async Task<QuestionnaireCatalog> SaveAsync(string path, object input)
        {
            using var response = await staff.PostAsJsonAsync(route + path, input);
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<QuestionnaireCatalog>())!;
        }

        var catalog = await SaveAsync("", new QuestionnaireInput([
            new("choice", 2, "Choice", "SingleChoice", true, ["A", "B"], null, "flag", "Yes"),
            new("flag", 1, "Flag", "YesNo", true, [], null, null, null)
        ]));
        var form = Assert.Single(catalog.Questionnaires);
        Assert.Equal("flag", form.Fields.First().Code);
        Assert.Equal("staff@example.test", form.ChangedBy);
        var id = form.QuestionnaireVersionId;
        catalog = await SaveAsync("/rules", new RulesInput(id, [
            new("check", 1, "choice", "Equal", "B", "Decline", "Fictional")
        ]));
        var rule = Assert.Single(catalog.Rules).RuleVersionId;
        using var preview = await staff.PostAsJsonAsync(route + "/preview",
            new PreviewInput(id, [new("flag", 0, ["Yes"])]));
        preview.EnsureSuccessStatusCode();
        var result = await preview.Content.ReadFromJsonAsync<QuestionnairePreview>();
        Assert.Equal(QuestionnaireIssueKind.Required, Assert.Single(result!.Issues).Kind);

        foreach (var scenario in new[] { "Yes", "No" })
            await SaveAsync("/simulations", new SimulationInput(id, rule, scenario,
                [new("flag", 0, [scenario]), new("choice", 0, ["B"])]));

        var history = (await staff.GetFromJsonAsync<QuestionnaireCatalog>(route))!.Simulations;
        Assert.Equal(2, history.Length);
        var hidden = history.Single(row => row.Scenario == "No");
        Assert.Empty(hidden.MatchedRuleCodes);
        Assert.Equal("Refer", hidden.Outcome);
        Assert.Equal("flag", Assert.Single(hidden.Answers).FieldCode);
        var matched = history.Single(row => row.Scenario == "Yes");
        Assert.Equal("Decline", matched.Outcome);
        Assert.Equal("check", Assert.Single(matched.MatchedRuleCodes));
        Assert.Equal(rule, matched.RuleVersionId);
        Assert.Equal(id, matched.QuestionnaireVersionId);
        Assert.Equal(productId, matched.ProductVersionId);
    }
}
