using Dapper;
using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.AcceptanceTests;

internal static class CustomerFixture
{
    internal const string Route = "/api/customers";
    internal static readonly RegistrationRequest Example = new(
        new IndividualDetails(
            new PersonalDetails("Dr", "Morgan", "Example", new DateOnly(1992, 2, 29), "British", "UK", "UK"),
            new EmploymentDetails("Designer", "Employed", null),
            new ContactDetails("morgan@example.test", null, null, "Email", true, false, null, null)),
        new PostalAddress("11 Example Road", null, "Town", null, "ZZ1 1ZZ", "UK"), new DateOnly(2025, 1, 1));

    internal static async Task<string> Register(HttpClient staff, RegistrationRequest input)
    {
        using var response = await staff.PostAsJsonAsync(Route, input);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerReference>())!.Reference;
    }
}

[Collection("Acceptance")]
public sealed class CustomerMatchTests
{
    private const string Matches = CustomerFixture.Route + "/matches";

    private static async Task<CustomerSummary[]> Find(HttpClient client, CustomerMatch request)
    {
        using var response = await client.PostAsJsonAsync(Matches, request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerSummary[]>())!;
    }

    [Fact]
    public async Task MatchIsScopedAndUsesConfiguredCriteriaAtTheAddressEffectiveDate()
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
        var customer = CustomerFixture.Example;
        var reference = await CustomerFixture.Register(staff, customer);
        var expected = new CustomerSummary(reference, "Morgan", "Example");
        var birth = customer.Details.Personal.DateOfBirth;
        var search = new CustomerMatch(" mORgan ", "EXAMPLE", birth, "zz11zz", customer.EffectiveFrom);
        Assert.Equal(expected, Assert.Single(await Find(staff, search)));
        Assert.Empty(await Find(staff, search with { Surname = "Different" }));
        Assert.Empty(await Find(staff, search with { DateOfBirth = birth.AddDays(1) }));
        Assert.Empty(await Find(staff, search with { EffectiveFrom = customer.EffectiveFrom.AddDays(-1) }));
        var invalid = search with { GivenNames = " " };
        Assert.Equal(HttpStatusCode.BadRequest, (await staff.PostAsJsonAsync(Matches, invalid)).StatusCode);

        var move = new AddressRequest(customer.Address with { Postcode = "ZZ2 2ZZ" }, new DateOnly(2026, 1, 1));
        var path = $"{CustomerFixture.Route}/{reference}/addresses";
        Assert.Equal(HttpStatusCode.NoContent, (await staff.PostAsJsonAsync(path, move)).StatusCode);
        Assert.Equal(expected, Assert.Single(await Find(staff, search with { EffectiveFrom = move.EffectiveFrom.AddDays(-1) })));
        var old = search with { EffectiveFrom = move.EffectiveFrom };
        Assert.Empty(await Find(staff, old));
        Assert.Equal(expected, Assert.Single(await Find(staff, old with { Postcode = move.Address.Postcode })));
        using var relaxed = new Api(login, true, matchPostcode: false);
        await relaxed.Expect("/health/ready", HttpStatusCode.OK, true);
        using var reviewer = relaxed.DemoClient("pas-staff");
        Assert.Equal(expected, Assert.Single(await Find(reviewer, old)));

        await using var db = await stack.Open();
        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-a', "AssignedSubject"='pas-broker'
            """);
        Assert.Equal(expected, Assert.Single(await Find(broker, search)));
        Assert.Empty(await Find(other, search));
        await db.ExecuteAsync("""UPDATE pas."Customer" SET "AssignedSubject"='colleague' """);
        Assert.Empty(await Find(broker, search));
        Assert.Equal(1, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."Customer" """));
        Assert.Equal(0, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."Customer_A" """));
    }
}
