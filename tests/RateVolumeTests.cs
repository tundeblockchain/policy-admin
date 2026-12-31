using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class RateVolumeTests
{
    private const int ExpectedRows = 440_481;
    private const string Imports = "/api/rate-imports";

    [Fact]
    public async Task ImportDefaultProductWithOneSyntheticBand()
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
        staff.Timeout = TimeSpan.FromMinutes(2);
        const string users = "/api/admin/users";
        var user = (await admin.GetFromJsonAsync<ManagedUser[]>(users))!.Single(u => u.Uid == "pas-staff");
        var role = new RoleChange("Configuration", ["products.manage", "rates.manage", "approvals.submit"], null);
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
        var id = (await product.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("productVersionId").GetGuid();
        using var body = new MultipartFormDataContent
        {
            { new StringContent(id.ToString()), "productVersionId" },
            { new StringContent("2030-01-01"), "effectiveFrom" },
            { new ByteArrayContent(CreateCsv(draft)), "file", "synthetic.csv" }
        };
        using var response = await staff.PostAsync(Imports, body);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Empty(result.GetProperty("errors").EnumerateArray());
        Assert.Equal(ExpectedRows, result.GetProperty("rowCount").GetInt32());
        var saved = Assert.Single((await staff.GetFromJsonAsync<JsonElement[]>(Imports))!);
        Assert.Equal(id, saved.GetProperty("productVersionId").GetGuid());
        Assert.Equal(ExpectedRows, saved.GetProperty("rowCount").GetInt32());
        Assert.Equal(JsonValueKind.Null, saved.GetProperty("effectiveTo").ValueKind);
        await VerifyExportAsync(staff, saved.GetProperty("rateVersionId").GetGuid());
    }

    private static async Task VerifyExportAsync(HttpClient manager, Guid versionId)
    {
        const string queue = "/api/publications";
        var submit = await manager.PostAsJsonAsync(queue, new { kind = "Rate", versionId });
        Assert.Equal(HttpStatusCode.NoContent, submit.StatusCode);
        var request = Assert.Single((await manager.GetFromJsonAsync<JsonElement[]>(queue))!);
        var id = request.GetProperty("id").GetGuid();
        var path = $"{queue}/{id}/rates";

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        using var response = await manager.GetAsync($"{path}/export", HttpCompletionOption.ResponseHeadersRead,
            timeout.Token);
        response.EnsureSuccessStatusCode();
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(timeout.Token));
        Assert.NotNull(await reader.ReadLineAsync(timeout.Token));
        var count = 0;
        while (await reader.ReadLineAsync(timeout.Token) is { } line)
        {
            Assert.NotEmpty(line);
            count++;
        }
        Assert.Equal(ExpectedRows, count);
    }

    private static byte[] CreateCsv(ProductDraft draft)
    {
        using var data = new MemoryStream();
        using var writer = new StreamWriter(data, new UTF8Encoding(false));
        writer.WriteLine("Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate");
        for (var term = draft.MinimumTermYears; term <= draft.MaximumTermYears; term++)
        {
            var maximum = Math.Min(draft.MaximumEntryAge, draft.MaximumExpiryAge - term);
            var lives = Enumerable.Range(draft.MinimumEntryAge, maximum - draft.MinimumEntryAge + 1)
                .SelectMany(age => new[] { $"{age},false", $"{age},true" }).ToArray();
            foreach (var benefit in Enum.GetNames<BenefitCode>())
            for (var first = 0; first < lives.Length; first++)
            {
                writer.WriteLine($"Single,{lives[first]},,,{term},{benefit},A,1.25");
                for (var second = first; second < lives.Length; second++)
                    writer.WriteLine($"Joint,{lives[first]},{lives[second]},{term},{benefit},A,2.25");
            }
        }
        writer.Flush();
        return data.ToArray();
    }
}
