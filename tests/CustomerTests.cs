using Dapper;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class CustomerTests
{
    private const string Path = "/api/customers";
    private static readonly RegistrationRequest Registration = new(
        new IndividualDetails(
            new PersonalDetails("Dr", "Morgan", "Example", new DateOnly(1992, 2, 29), "British", "UK", "UK"),
            new EmploymentDetails("Designer", "Employed", null),
            new ContactDetails("morgan@example.test", null, null, "Email", true, false, null, null)),
        new PostalAddress("11 Example Road", "Flat 2", "Town", null, "ZZ1 1ZZ", "UK"), new DateOnly(2025, 1, 1));

    [Fact]
    public async Task RegisterSearchMoveAndProtectCustomerHistory()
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
        using var other = api.DemoClient("pas-broker-b");

        Assert.Equal(HttpStatusCode.Forbidden, (await broker.PostAsJsonAsync(Path, Registration)).StatusCode);
        var invalid = Registration with { Address = Registration.Address with { Town = " " } };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync(Path, invalid)).StatusCode);
        var response = await staff.PostAsJsonAsync(Path, Registration);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var reference = (await response.Content.ReadFromJsonAsync<CustomerReference>())!.Reference;
        Assert.Equal("CUS-000001", reference);
        var route = $"{Path}/{reference}";
        Assert.Equal(route, response.Headers.Location!.AbsolutePath);
        var found = await admin.GetFromJsonAsync<CustomerSummary[]>(Path + "?search=mORgan%20ex");
        Assert.Equal(new CustomerSummary(reference, "Morgan", "Example"), Assert.Single(found!));
        Assert.Empty((await broker.GetFromJsonAsync<CustomerSummary[]>(Path))!);
        Assert.Equal(HttpStatusCode.NotFound, (await broker.GetAsync(route)).StatusCode);

        var change = new AddressRequest(Registration.Address with { Line1 = "12 Example Road", Line2 = null },
            new DateOnly(2026, 2, 1));
        var move = route + "/addresses";
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.PostAsJsonAsync(move, change)).StatusCode);
        var edits = await Task.WhenAll(admin.PostAsJsonAsync(move, change), admin.PostAsJsonAsync(move, change));
        Assert.Single(edits, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(edits, r => r.StatusCode == HttpStatusCode.Conflict);

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        var customer = await staff.GetFromJsonAsync<CustomerRecord>(route, options);
        Assert.Equal(Registration.Details, customer!.Details);
        Assert.Equal(new SimulatedChecks("Simulated", "Simulated"), customer.Checks);
        Assert.Equal(2, customer.Addresses.Length);
        Assert.Equal(change.Address, customer.Addresses[0].Address);
        Assert.Equal(AddressSource.Manual, customer.Addresses[0].Source);
        Assert.Null(customer.Addresses[0].EffectiveUntilExclusive);
        Assert.Equal(Registration.Address, customer.Addresses[1].Address);
        Assert.Equal(change.EffectiveFrom, customer.Addresses[1].EffectiveUntilExclusive);

        await using var db = await stack.Open();
        Assert.Equal("admin@example.test", await db.QuerySingleAsync<string>("""
            SELECT a."ChangedBy" FROM pas."CustomerAddress_A" h
            JOIN pas."Audit" a ON h."ReplacedBy" = a."EventID" AND a."UID" = h."CustomerReference"
            WHERE a."Field" = 'Line2' AND a."Before" = 'Flat 2' AND a."After" IS NULL
              AND h."ChangedBy" = 'staff@example.test' AND h."EffectiveUntilExclusive" IS NULL
            """));

        // Assign synthetic records via the fixture owner. Clients cannot choose their own scope.
        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-a', "AssignedSubject"='pas-broker'
            """);
        Assert.Single((await broker.GetFromJsonAsync<CustomerSummary[]>(Path))!);
        Assert.Equal(HttpStatusCode.OK, (await broker.GetAsync(route)).StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<CustomerSummary[]>(Path + "?search=" + reference))!);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(route)).StatusCode);
        await db.ExecuteAsync("""UPDATE pas."Customer" SET "AssignedSubject"='colleague' """);
        Assert.Empty((await broker.GetFromJsonAsync<CustomerSummary[]>(Path))!);
        Assert.Equal(HttpStatusCode.NotFound, (await broker.GetAsync(route)).StatusCode);
        var role = await db.QuerySingleAsync<long>("""SELECT "Revision" FROM pas."Role" WHERE "Name"='Broker' """);
        var grants = new RoleChange("Broker", ["customers.fetch", "brokerage.viewAll"], role);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync("/api/admin/roles", grants)).StatusCode);
        Assert.Single((await broker.GetFromJsonAsync<CustomerSummary[]>(Path))!);
        Assert.Equal(HttpStatusCode.OK, (await broker.GetAsync(route)).StatusCode);
        await db.ExecuteAsync("""UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-b' """);
        Assert.Equal(HttpStatusCode.NotFound, (await broker.GetAsync(route)).StatusCode);
        Assert.Empty((await broker.GetFromJsonAsync<CustomerSummary[]>(Path))!);
    }
}
