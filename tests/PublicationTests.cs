using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Publications;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class PublicationTests
{
    private const string Queue = "/api/publications";

    [Fact]
    public async Task IndependentPublicationClosesPredecessorsAndComparesRates()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var login = await stack.CreateLogin();
        await stack.Grant();
        using var api = new Api(login, true);
        await api.Expect("/health/ready", HttpStatusCode.OK, true);
        using var maker = api.DemoClient("pas-admin");
        using var checker = api.DemoClient("pas-staff");
        using var broker = api.DemoClient("pas-broker");
        const string users = "/api/admin/users";
        var user = (await maker.GetFromJsonAsync<ManagedUser[]>(users))!.Single(u => u.Uid == "pas-admin");
        var role = new RoleChange("Configurator", ["products.manage", "rates.manage", "approvals.approve"], null);
        (await maker.PostAsJsonAsync("/api/admin/roles", role)).EnsureSuccessStatusCode();
        var assignment = new Assignment(user.Uid, [.. user.Roles, role.Name], true, user.Revision);
        (await maker.PutAsJsonAsync(users, assignment)).EnsureSuccessStatusCode();

        var start = new DateOnly(2030, 1, 1);
        var replacement = start.AddYears(1);
        var successor = replacement.AddYears(1);
        var product = await CreateProductAsync(maker, start);
        await PublishAsync(maker, checker, "Product", product);
        var initial = await ImportRatesAsync(maker, product, start, "2");
        await PublishAsync(maker, checker, "Rate", initial);
        // An invalid replacement must leave both the published period and the version list intact.
        var before = await maker.GetStringAsync("/api/rate-imports");
        var invalid = await UploadRatesAsync(maker, product, replacement, "invalid");
        Assert.NotEmpty(invalid.GetProperty("errors").EnumerateArray());
        Assert.Equal(before, await maker.GetStringAsync("/api/rate-imports"));
        var active = (await checker.GetFromJsonAsync<PublicationItem[]>(Queue))!.Single(p => p.VersionId == initial);
        Assert.Equal("Published", active.Status);
        Assert.Null(active.EffectiveTo);
        var revised = await ImportRatesAsync(maker, product, replacement, "2.5");
        await PublishAsync(maker, checker, "Rate", revised, async id =>
            await CheckReviewAsync(checker, broker, id, initial));

        await PublishAsync(maker, checker, "Product", await CreateProductAsync(maker, successor));
        var history = (await checker.GetFromJsonAsync<PublicationItem[]>(Queue))!;
        Assert.All(history, row => Assert.Equal("Published", row.Status));
        Assert.Equal(replacement, history.Single(p => p.VersionId == initial).EffectiveTo);
        Assert.Equal(successor, history.Single(p => p.VersionId == revised).EffectiveTo);
        Assert.Equal(successor, history.Single(p => p.VersionId == product).EffectiveTo);
    }

    private static async Task<Guid> CreateProductAsync(HttpClient maker, DateOnly start)
    {
        var draft = ProductDraft.CreateDefaults() with
        {
            EffectiveFrom = start, CoverBands = ["A"], MinimumEntryAge = 35, MaximumEntryAge = 35,
            MinimumTermYears = 20, MaximumTermYears = 20, AllowJointFirstDeath = false,
            AllowAdditional = false, AllowAccelerated = false
        };
        using var response = await maker.PostAsJsonAsync("/api/product-versions", draft);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("productVersionId").GetGuid();
    }

    private static async Task<Guid> ImportRatesAsync(HttpClient maker, Guid product, DateOnly start, string rate)
    {
        var result = await UploadRatesAsync(maker, product, start, rate);
        return result.GetProperty("rateVersionId").GetGuid();
    }

    private static async Task<JsonElement> UploadRatesAsync(HttpClient maker, Guid product, DateOnly start, string rate)
    {
        var csv = $"""
            Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate
            Single,35,false,,,20,Life,A,1
            Single,35,true,,,20,Life,A,{rate}
            """;
        using var body = new MultipartFormDataContent
        {
            { new StringContent(product.ToString()), "productVersionId" },
            { new StringContent(start.ToString("O")), "effectiveFrom" },
            { new StringContent(csv), "file", "rates.csv" }
        };
        using var response = await maker.PostAsync("/api/rate-imports", body);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task PublishAsync(HttpClient maker, HttpClient checker, string kind, Guid versionId,
        Func<Guid, Task>? review = null)
    {
        var submission = await maker.PostAsJsonAsync(Queue, new { kind, versionId });
        Assert.Equal(HttpStatusCode.NoContent, submission.StatusCode);
        var row = (await checker.GetFromJsonAsync<PublicationItem[]>(Queue))!.Single(p => p.VersionId == versionId);
        Assert.True(row.CanApprove);
        var path = $"{Queue}/{row.Id}/approve";
        var change = new { row.Revision };
        Assert.Equal(HttpStatusCode.Forbidden, (await maker.PostAsJsonAsync(path, change)).StatusCode);
        if (review != null)
            await review(row.Id);
        Assert.Equal(HttpStatusCode.NoContent, (await checker.PostAsJsonAsync(path, change)).StatusCode);
    }

    private static async Task CheckReviewAsync(HttpClient checker, HttpClient broker, Guid id, Guid previous)
    {
        var path = $"{Queue}/{id}/rates";
        const string filter = "?age=35&smoker=true&termYears=20&benefitCode=Life&coverBand=A";
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(path + "/export")).StatusCode);
        var first = await checker.GetFromJsonAsync<JsonElement>(path + "?pageSize=1&page=1");
        var second = await checker.GetFromJsonAsync<JsonElement>(path + "?pageSize=1&page=2");
        Assert.Equal(2, first.GetProperty("totalCount").GetInt32());
        Assert.NotEqual(first.GetProperty("items")[0].GetProperty("firstSmoker").GetBoolean(),
            second.GetProperty("items")[0].GetProperty("firstSmoker").GetBoolean());
        var result = await checker.GetFromJsonAsync<JsonElement>(path + filter);
        Assert.Equal(previous, result.GetProperty("previousRateVersionId").GetGuid());
        var item = Assert.Single(result.GetProperty("items").EnumerateArray());
        Assert.Equal("2", item.GetProperty("previousRate").GetString());
        Assert.Equal("2.5", item.GetProperty("annualRate").GetString());
        Assert.Equal("25.00", item.GetProperty("percentageChange").GetString());
        using var csv = await checker.GetAsync(path + "/export" + filter);
        Assert.Equal("text/csv", csv.Content.Headers.ContentType?.MediaType);
        var lines = (await csv.Content.ReadAsStringAsync()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.EndsWith(",2.5,2,25.00", lines.Last().TrimEnd());
    }
}
