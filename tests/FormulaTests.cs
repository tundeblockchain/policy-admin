using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Simulations;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed partial class FormulaTests
{
    private const string Formulas = "/api/formulas";
    private const string Simulations = Formulas + "/simulations";
    private static readonly DateOnly Start = new(2027, 4, 1);

    [Fact]
    public async Task PreservePairedBreakdownsAndMissingJointRates()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var login = await stack.CreateLogin();
        await stack.Grant();
        using var api = new Api(login, true);
        await api.Expect("/health/ready", HttpStatusCode.OK, true);
        using var admin = api.DemoClient("pas-admin");
        using var broker = api.DemoClient("pas-broker");
        const string users = "/api/admin/users";
        var user = (await admin.GetFromJsonAsync<ManagedUser[]>(users))!.Single(u => u.Uid == "pas-admin");
        var role = new RoleChange("Configurator",
            ["products.manage", "rates.manage", "quotes.calculate", "quotes.breakdown", "customers.fetch"], null);
        (await admin.PostAsJsonAsync("/api/admin/roles", role)).EnsureSuccessStatusCode();
        var assignment = new Assignment(user.Uid, [.. user.Roles, role.Name], true, user.Revision);
        (await admin.PutAsJsonAsync(users, assignment)).EnsureSuccessStatusCode();

        var draft = ProductDraft.CreateDefaults() with
        {
            EffectiveFrom = Start, CoverBands = ["A", "B"], BandUpperLimitsGbp = [250000m],
            MinimumEntryAge = 36, MaximumEntryAge = 36,
            MinimumTermYears = 25, MaximumTermYears = 25, AllowJointFirstDeath = false, AllowAdditional = false,
            MinimumCriticalIllnessGbp = 1000m, MaximumCriticalIllnessGbp = 50000m
        };
        using var saved = await admin.PostAsJsonAsync("/api/product-versions", draft);
        saved.EnsureSuccessStatusCode();
        var version = (await saved.Content.ReadFromJsonAsync<ProductVersion>())!;
        Assert.Equal(250000m, Assert.Single(version.BandUpperLimitsGbp));
        var product = version.ProductVersionId;
        var rates = await ImportRatesAsync(admin, product);
        var query = $"?productVersionId={product}";
        var defaults = (await admin.GetFromJsonAsync<FormulaRequest>(Formulas + "/defaults" + query))!;
        Assert.Equal(2, defaults.Benefits.Length);
        var current = await SaveFormulaAsync(admin, defaults);
        var proposed = await SaveFormulaAsync(admin, defaults with { PolicyFeeGbp = 10m });
        using var checker = api.DemoClient("pas-staff");
        await PublishVersionAsync(admin, checker, "Product", product);
        await PublishVersionAsync(admin, checker, "Rate", rates);
        using var noEvidence = await admin.PostAsJsonAsync(FormulaQueue, new { formulaVersionId = current, effectiveFrom = Start });
        Assert.Equal(HttpStatusCode.Conflict, noEvidence.StatusCode);
        var versions = await admin.GetFromJsonAsync<FormulaVersion[]>(Formulas + query);
        Assert.Equal(2, versions!.Length);
        Assert.Equal(10m, versions.Single(v => v.FormulaVersionId == proposed).PolicyFeeGbp);
        var single = new ScenarioRequest(Start, 36, false, null, null, 25, "Monthly",
            [new("Life", "A", 250000m), new("CriticalIllnessAccelerated", "A", 50000m)]);
        var joint = single with { SecondAge = 36, SecondSmoker = true };
        var request = new SimulationRequest(product, current, rates, proposed, rates, [single, joint]);
        using var comparison = await admin.PostAsJsonAsync(Simulations, request);
        Assert.Equal(HttpStatusCode.Created, comparison.StatusCode);
        var detail = (await comparison.Content.ReadFromJsonAsync<SimulationDetail>())!;
        Assert.Null(detail.Scenarios[0].SecondAge);
        Assert.Equal(36, detail.Scenarios[1].SecondAge);
        var singleId = detail.Scenarios.Single(s => s.SecondAge == null).ScenarioId;
        var result = detail.Results.Single(r => r.ScenarioId == singleId && !r.IsProposed);
        Assert.Equal(350m, result.AnnualGbp);
        Assert.Equal(29.17m, result.RegularInstalmentGbp);
        Assert.Equal(29.13m, result.LastInstalmentGbp);
        Assert.Equal(360m, detail.Results.Single(r => r.ScenarioId == singleId && r.IsProposed).AnnualGbp);
        Assert.Equal(4, detail.Results.Length);
        Assert.All(detail.Results.Where(r => r.ScenarioId != singleId), row =>
        {
            Assert.Equal("MissingJointRate", row.FailureCode);
            Assert.Null(row.AnnualGbp);
        });
        Assert.Equal(4, detail.Benefits.Length);
        var header = Assert.Single((await admin.GetFromJsonAsync<SimulationHeader[]>(Simulations + query))!);
        Assert.Equal(detail.Batch, header);
        Assert.Equal(user.Username, header.ChangedBy);
        var path = $"{Simulations}/{header.BatchId}{query}";
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(path)).StatusCode);
        var history = (await admin.GetFromJsonAsync<SimulationDetail>(path))!;
        Assert.Equal(detail.Scenarios, history.Scenarios);
        Assert.Equal(detail.Covers, history.Covers);
        Assert.Equal(detail.Results, history.Results);
        Assert.Equal(detail.Benefits, history.Benefits);
        await VerifyFormulaPublicationAsync(admin, checker, broker, current, proposed);
        await VerifyApplicationAsync(admin, checker, broker, product);
        await VerifyExpiryAsync(stack, admin);
    }

    private static async Task<Guid> SaveFormulaAsync(HttpClient client, FormulaRequest request)
    {
        using var response = await client.PostAsJsonAsync(Formulas, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<FormulaVersion>())!.FormulaVersionId;
    }

    private static async Task<Guid> ImportRatesAsync(HttpClient client, Guid product)
    {
        const string csv = """
            Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate
            Single,36,false,,,25,Life,A,0.92
            Single,36,true,,,25,Life,A,2
            Single,36,false,,,25,CriticalIllnessAccelerated,A,2.4
            Single,36,true,,,25,CriticalIllnessAccelerated,A,4
            Single,36,false,,,25,Life,B,1
            Single,36,true,,,25,Life,B,2
            Single,36,false,,,25,CriticalIllnessAccelerated,B,2.4
            Single,36,true,,,25,CriticalIllnessAccelerated,B,4
            """;
        using var body = new MultipartFormDataContent
        {
            { new StringContent(product.ToString()), "productVersionId" },
            { new StringContent(Start.ToString("O")), "effectiveFrom" },
            { new StringContent(csv), "file", "rates.csv" }
        };
        using var response = await client.PostAsync("/api/rate-imports", body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("rateVersionId").GetGuid();
    }
}
