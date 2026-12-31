using Dapper;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PolicyAdmin.Repository.Models;
using static PolicyAdmin.AcceptanceTests.CustomerFixture;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed partial class CustomerMergeTests
{
    private const string Merges = Route + "/merges";
    private const string Email = "contact.email";
    private const string Occupation = "employment.occupation";
    private const string Residential = "addresses.Residential";
    private sealed record Catalog(ManagedRole[] Roles);
    private sealed record Comparison(string SurvivorRevision, string DuplicateRevision, string[] Fields);
    private sealed record Review(string Id, string Revision, bool CanDecide, Dictionary<string, string> Choices,
        Comparison? Comparison);

    private static async Task<HttpStatusCode> Post(HttpClient client, string route, object input)
    {
        using var response = await client.PostAsJsonAsync(route, input);
        return response.StatusCode;
    }

    private static async Task<Review> Request(HttpClient client) =>
        Assert.Single((await client.GetFromJsonAsync<Review[]>(Merges))!);

    private static async Task GrantReview(HttpClient admin, string name)
    {
        const string route = "/api/admin/roles";
        var catalog = (await admin.GetFromJsonAsync<Catalog>(route))!;
        var role = catalog.Roles.Single(item => item.Name == name);
        if (role.Permissions.Contains("customers.approve"))
            return;

        var change = new RoleChange(role.Name, [.. role.Permissions, "customers.approve"], role.Revision);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(route, change)).StatusCode);
    }

    [Fact]
    public async Task IndependentReviewPreservesManualSelectionsHistoryAndScopedAliases()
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
        await GrantReview(admin, "Staff");
        await GrantReview(admin, "System Administrator");
        var survivor = await Register(staff, Example);
        var alternate = Example with
        {
            Details = Example.Details with
            {
                Contact = Example.Details.Contact with { Email = "second@example.test" },
                Employment = Example.Details.Employment with { Occupation = "Writer" }
            },
            Address = Example.Address with { Line1 = "99 Example Road" }
        };
        var duplicate = await Register(staff, alternate);
        var compare = $"{Merges}/compare?survivor={survivor}&duplicate={duplicate}";
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(compare)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(Merges)).StatusCode);
        var fields = (await admin.GetFromJsonAsync<Comparison>(compare))!;
        Assert.Equal(new[] { Residential, Email, Occupation }, fields.Fields.Order());
        var choices = new Dictionary<string, string> { [Email] = "duplicate", [Occupation] = "survivor" };
        var input = new { survivor, duplicate, choices, fields.SurvivorRevision, fields.DuplicateRevision };
        Assert.Equal(HttpStatusCode.BadRequest, await Post(admin, Merges, input));
        choices[Residential] = "duplicate";
        Assert.Equal(HttpStatusCode.Forbidden, await Post(staff, Merges, input));
        Assert.Equal(HttpStatusCode.NoContent, await Post(admin, Merges, input));
        var pending = await Request(staff);
        Assert.True(pending.CanDecide);
        Assert.Equal(choices, pending.Choices);
        var approve = $"{Merges}/{pending.Id}/approve";
        var decision = new { pending.Revision };
        Assert.Equal(HttpStatusCode.Forbidden, await Post(admin, approve, decision));
        Assert.Equal(HttpStatusCode.Forbidden, await Post(broker, approve, decision));
        Assert.Equal(HttpStatusCode.BadRequest, await Post(staff, $"{Merges}/{pending.Id}/reject", decision));

        await using var db = await stack.Open();
        Assert.Equal(2, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."Customer" """));
        Assert.Equal(HttpStatusCode.NoContent, await Post(staff, approve, decision));
        Assert.Equal(HttpStatusCode.Conflict, await Post(staff, approve, decision));
        Assert.Equal(1, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."Customer" """));
        Assert.Equal(2, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."Customer_A" """));
        Assert.Equal(1, await db.QuerySingleAsync<int>("""
            SELECT count(*) FROM pas."CustomerAddress_A" WHERE "CustomerReference"=@duplicate
            """, new { duplicate }));
        Assert.Equal(survivor, await db.QuerySingleAsync<string>("""
            SELECT "Survivor" FROM pas."CustomerAlias" WHERE "Reference"=@duplicate
            """, new { duplicate }));
        var changed = await db.QueryAsync<string>("""
            SELECT audit."Field" FROM pas."CustomerMerge" m
            JOIN pas."CustomerMerge_A" h ON h."ReplacedBy"=m."Revision" AND h."Id"=m."Id"
            JOIN pas."CustomerAlias" a ON a."EventID"=m."Revision" AND a."Reference"=m."Duplicate"
            JOIN pas."Audit" audit ON audit."EventID"=m."Revision" AND audit."UID"=m."Survivor"
            WHERE m."Survivor"=@survivor AND m."Status"='Approved' AND h."Status"='Pending'
              AND h."ChangedBy"='admin@example.test' AND audit."ChangedBy"='staff@example.test'
              AND ((audit."Field"='Email' AND audit."Before"=@oldEmail AND audit."After"=@newEmail)
                OR (audit."Field" LIKE 'Address.%.Line1' AND audit."Before"=@oldLine AND audit."After"=@newLine))
            """, new
        {
            survivor,
            oldEmail = Example.Details.Contact.Email,
            newEmail = alternate.Details.Contact.Email,
            oldLine = Example.Address.Line1,
            newLine = alternate.Address.Line1
        });
        Assert.Contains("Email", changed);
        Assert.Contains("Address.Residential.2025-01-01.Line1", changed);
        foreach (var reference in new[] { survivor, duplicate })
        {
            var record = await staff.GetFromJsonAsync<JsonElement>($"{Route}/{reference}");
            Assert.Equal(survivor, record.GetProperty("reference").GetString());
            var details = record.GetProperty("details");
            Assert.Equal(alternate.Details.Contact.Email, details.GetProperty("contact").GetProperty("email").GetString());
            Assert.Equal(Example.Details.Employment.Occupation,
                details.GetProperty("employment").GetProperty("occupation").GetString());
            var address = Assert.Single(record.GetProperty("addresses").EnumerateArray());
            Assert.Equal(alternate.Address.Line1, address.GetProperty("address").GetProperty("line1").GetString());
            Assert.Equal(HttpStatusCode.NotFound, (await broker.GetAsync($"{Route}/{reference}")).StatusCode);
        }
    }
}
