using System.Net;
using System.Net.Http.Json;
using Dapper;
using static PolicyAdmin.AcceptanceTests.CustomerFixture;

namespace PolicyAdmin.AcceptanceTests;

internal static class PersonalLinks
{
    internal sealed record Link(string Id, string Revision, string RelatedReference, string DisplayName, string Type,
        DateOnly EffectiveFrom, DateOnly? EffectiveUntilExclusive);
    internal sealed record Input(string RelatedReference, string Type, DateOnly EffectiveFrom,
        DateOnly? EffectiveUntilExclusive = null);

    internal static string PathFor(string reference) => $"{Route}/{reference}/personal-relationships";

    internal static async Task<Link[]> Read(HttpClient client, string reference) =>
        (await client.GetFromJsonAsync<Link[]>(PathFor(reference)))!;

    internal static async Task<HttpStatusCode> Add(HttpClient client, string reference, Input input)
    {
        using var response = await client.PostAsJsonAsync(PathFor(reference), input);
        return response.StatusCode;
    }

    internal static async Task<HttpStatusCode> Amend(HttpClient client, string reference, Link link)
    {
        var body = new { link.Revision, link.RelatedReference, link.Type, link.EffectiveFrom, link.EffectiveUntilExclusive };
        using var response = await client.PutAsJsonAsync($"{PathFor(reference)}/{link.Id}", body);
        return response.StatusCode;
    }
}

[Collection("Acceptance")]
public sealed class PersonalRelationshipTests
{
    [Fact]
    public async Task BothViewsShareOneRevisionAndRetainEndedHistoryWithoutLeakingAcrossBrokerages()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var login = await stack.CreateLogin();
        await stack.Grant();
        using var api = new Api(login, true);
        await api.Expect("/health/ready", HttpStatusCode.OK, true);
        using var staff = api.DemoClient("pas-staff");
        using var admin = api.DemoClient("pas-admin");
        using var broker = api.DemoClient("pas-broker");
        using var other = api.DemoClient("pas-broker-b");
        var first = await Register(staff, Example);
        var second = await Register(staff, Example with
        {
            Details = Example.Details with { Personal = Example.Details.Personal with { GivenNames = "Ari" } }
        });
        var start = new DateOnly(2025, 1, 1);
        var end = new DateOnly(2026, 1, 1);
        var input = new PersonalLinks.Input(second, "Spouse", start);
        await api.Expect(PersonalLinks.PathFor(first), HttpStatusCode.Unauthorized);
        Assert.Empty(await PersonalLinks.Read(staff, first));
        Assert.Equal(HttpStatusCode.BadRequest, await PersonalLinks.Add(staff, second, input));
        Assert.Equal(HttpStatusCode.BadRequest, await PersonalLinks.Add(staff, first,
            input with { EffectiveUntilExclusive = start }));
        Assert.Equal(HttpStatusCode.BadRequest, await PersonalLinks.Add(staff, first, input with { Type = "Policyholder" }));
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Add(staff, first, input));
        Assert.Equal(HttpStatusCode.Conflict, await PersonalLinks.Add(staff, second, input with { RelatedReference = first }));
        var link = Assert.Single(await PersonalLinks.Read(staff, first));
        Assert.False(string.IsNullOrWhiteSpace(link.Revision));
        Assert.Equal(new PersonalLinks.Link(link.Id, link.Revision, second, "Ari Example", "Spouse", start, null), link);
        var reverse = Assert.Single(await PersonalLinks.Read(staff, second));
        Assert.Equal(link with { RelatedReference = first, DisplayName = "Morgan Example" }, reverse);

        var amended = link with { Type = "Partner", EffectiveFrom = start.AddDays(1) };
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Amend(admin, first, amended));
        Assert.Equal(HttpStatusCode.Conflict, await PersonalLinks.Amend(staff, second, reverse));
        var edited = Assert.Single(await PersonalLinks.Read(staff, second));
        Assert.NotEqual(reverse.Revision, edited.Revision);
        Assert.Equal(reverse with { Revision = edited.Revision, Type = "Partner", EffectiveFrom = amended.EffectiveFrom }, edited);
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Amend(staff, second,
            edited with { EffectiveUntilExclusive = end }));
        Assert.Equal(end, Assert.Single(await PersonalLinks.Read(staff, first)).EffectiveUntilExclusive);

        await using var db = await stack.Open();
        var archived = await db.QueryAsync<string>("""
            SELECT h."Type" || ':' || h."ChangedBy" || ':' || a."Field" || ':' || a."ChangedBy"
            FROM pas."PersonalRelationship_A" h
            JOIN pas."Audit" a ON h."ReplacedBy" = a."EventID"
            WHERE h."Id" = @id AND a."DateModified" IS NOT NULL AND
              ((a."Field" = 'Type' AND a."Before"='Spouse' AND a."After"='Partner')
               OR (a."Field" = 'EffectiveUntilExclusive' AND a."Before" IS NULL AND a."After"='2026-01-01'))
            ORDER BY h."ReplacedBy"
            """, new { id = Guid.Parse(link.Id) });
        Assert.Equal(["Spouse:staff@example.test:Type:admin@example.test",
            "Partner:admin@example.test:EffectiveUntilExclusive:staff@example.test"], archived);

        var parent = input with { Type = "Parent", EffectiveFrom = end };
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Add(staff, first, parent));
        Assert.Contains(await PersonalLinks.Read(staff, second), row =>
            row.Type == "Child" && row.RelatedReference == first && row.EffectiveFrom == end);
        Assert.Contains(await PersonalLinks.Read(staff, first), row =>
            row.Type == "Partner" && row.EffectiveUntilExclusive == end);
        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-a', "AssignedSubject"='pas-broker'
            """);
        Assert.Contains(await PersonalLinks.Read(broker, first), row => row.Type == "Parent");
        Assert.Equal(HttpStatusCode.Forbidden, await PersonalLinks.Add(broker, first, input));
        Assert.Equal(HttpStatusCode.Forbidden, await PersonalLinks.Amend(broker, second, edited));
        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-b', "AssignedSubject"='pas-broker-b'
            WHERE "Reference"=@second
            """, new { second });
        Assert.Empty(await PersonalLinks.Read(broker, first));
        Assert.Empty(await PersonalLinks.Read(other, second));
        Assert.Equal(HttpStatusCode.NotFound, (await broker.GetAsync(PersonalLinks.PathFor(second))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(PersonalLinks.PathFor(first))).StatusCode);
        Assert.Equal(2, (await PersonalLinks.Read(staff, first)).Length);
    }
}
