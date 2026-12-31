using Dapper;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class CustomerRelationshipTests
{
    private const string Customers = "/api/customers";

    private static string Route(string reference) => $"{Customers}/{reference}/relationships";

    private static async Task<string> Register(HttpClient staff, string givenName)
    {
        var request = new RegistrationRequest(
            new IndividualDetails(
                new PersonalDetails("Dr", givenName, "Example", new DateOnly(1992, 2, 29), "British", "UK", "UK"),
                new EmploymentDetails("Designer", "Employed", null),
                new ContactDetails($"{givenName}@example.test", null, null, "Email", true, false, null, null)),
            new PostalAddress("11 Example Road", null, "Town", null, "ZZ1 1ZZ", "UK"), new DateOnly(2025, 1, 1));
        using var response = await staff.PostAsJsonAsync(Customers, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerReference>())!.Reference;
    }

    private static async Task<JsonElement[]> Links(HttpClient client, string reference)
    {
        using var response = await client.GetAsync(Route(reference));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement[]>())!;
    }

    private static void AssertLink(JsonElement link, string reference, string name, params string[] roles)
    {
        // Do not expose contact, underwriting, policy identifiers or other private data.
        Assert.Equal(["displayName", "reference", "roles"], link.EnumerateObject().Select(p => p.Name).Order());
        Assert.Equal(reference, link.GetProperty("reference").GetString());
        Assert.Equal(name, link.GetProperty("displayName").GetString());
        Assert.Equal(roles, link.GetProperty("roles").Deserialize<string[]>());
    }

    [Fact]
    public async Task JointRolesAreContextSpecificAndRespectBothCustomersAccess()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var login = await stack.CreateLogin();
        await stack.Grant();
        using var api = new Api(login, true);
        await api.Expect("/health/ready", HttpStatusCode.OK, true);
        using var staff = api.DemoClient("pas-staff");
        using var broker = api.DemoClient("pas-broker");
        using var other = api.DemoClient("pas-broker-b");
        var payer = await Register(staff, "Morgan");
        var joint = await Register(staff, "Rowan");
        Assert.Empty(await Links(staff, payer));
        await api.Expect(Route(payer), HttpStatusCode.Unauthorized);

        await using var db = await stack.Open();
        // Synthetic memberships use their registration metadata inside this disposable database only.
        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-a', "AssignedSubject"='pas-broker';
            INSERT INTO pas."CustomerRelationship"
                ("Context", "Reference", "Role", "EventID", "ChangedBy", "DateModified")
            SELECT 'joint-cover', c."Reference", r.label, c."EventID", c."ChangedBy", c."DateModified"
            FROM pas."Customer" c
            CROSS JOIN (VALUES ('Life assured'), ('Policyholder'), ('Premium payer')) AS r(label)
            WHERE c."Reference" = @payer OR r.label <> 'Premium payer'
            """, new { payer });

        AssertLink(Assert.Single(await Links(broker, payer)), joint, "Rowan Example", "Life assured", "Policyholder");
        AssertLink(Assert.Single(await Links(broker, joint)), payer, "Morgan Example",
            "Life assured", "Policyholder", "Premium payer");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(Route(payer))).StatusCode);

        await db.ExecuteAsync("""
            INSERT INTO pas."CustomerRelationship"
                ("Context", "Reference", "Role", "EventID", "ChangedBy", "DateModified")
            SELECT 'other-cover', "Reference", 'Policyholder', "EventID", "ChangedBy", "DateModified"
            FROM pas."Customer"
            """);
        Assert.Collection(await Links(staff, payer),
            link => AssertLink(link, joint, "Rowan Example", "Life assured", "Policyholder"),
            link => AssertLink(link, joint, "Rowan Example", "Policyholder"));

        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "AssignedSubject"='colleague' WHERE "Reference"=@joint
            """, new { joint });
        Assert.Empty(await Links(broker, payer));
        Assert.Equal(HttpStatusCode.NotFound, (await broker.GetAsync(Route(joint))).StatusCode);

        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-b', "AssignedSubject"='pas-broker-b'
            WHERE "Reference"=@joint
            """, new { joint });
        Assert.Empty(await Links(broker, payer));
        Assert.Empty(await Links(other, joint));
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(Route(payer))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await broker.GetAsync(Route(joint))).StatusCode);
        Assert.NotEmpty(await Links(staff, joint));
    }
}
