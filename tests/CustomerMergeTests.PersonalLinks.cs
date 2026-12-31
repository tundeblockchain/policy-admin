using System.Net;
using System.Net.Http.Json;
using Dapper;
using static PolicyAdmin.AcceptanceTests.CustomerFixture;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class CustomerMergeTests
{
    [Fact]
    public async Task MergeRejectsSelfLinksAndStaleComparisonsThenTransfersReciprocalHistory()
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
        await GrantReview(admin, "Staff");
        var survivor = await Register(staff, Example);
        var duplicate = await Register(staff, Example);
        var third = await Register(staff, Example with
        {
            Details = Example.Details with { Personal = Example.Details.Personal with { GivenNames = "Ari" } }
        });
        var compare = $"{Merges}/compare?survivor={survivor}&duplicate={duplicate}";

        async Task<object> Proposal()
        {
            var fields = (await admin.GetFromJsonAsync<Comparison>(compare))!;
            var choices = fields.Fields.ToDictionary(name => name, _ => "survivor");
            return new { survivor, duplicate, choices, fields.SurvivorRevision, fields.DuplicateRevision };
        }

        var before = await Proposal();
        var spouse = new PersonalLinks.Input(third, "Spouse", new DateOnly(2025, 1, 1));
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Add(staff, duplicate, spouse));
        Assert.Equal(HttpStatusCode.Conflict, await Post(admin, Merges, before));
        var invalid = $"{Merges}/compare?survivor={third}&duplicate={duplicate}";
        Assert.Equal(HttpStatusCode.Conflict, (await admin.GetAsync(invalid)).StatusCode);

        var link = Assert.Single(await PersonalLinks.Read(staff, duplicate));
        Assert.Equal(HttpStatusCode.NoContent, await Post(admin, Merges, await Proposal()));
        var request = await Request(staff);
        Assert.True(request.CanDecide);
        var decision = await Post(staff, $"{Merges}/{request.Id}/approve", new { request.Revision });
        Assert.Equal(HttpStatusCode.NoContent, decision);
        var current = Assert.Single(await PersonalLinks.Read(staff, survivor));
        Assert.NotEqual(link.Revision, current.Revision);
        Assert.Equal(link with { Revision = current.Revision }, current);
        Assert.Equal(current, Assert.Single(await PersonalLinks.Read(staff, duplicate)));
        var reciprocal = Assert.Single(await PersonalLinks.Read(staff, third));
        Assert.Equal(survivor, reciprocal.RelatedReference);
        Assert.Equal(current.Id, reciprocal.Id);
        Assert.Equal(HttpStatusCode.Conflict, await PersonalLinks.Add(staff, duplicate, spouse));
        await using var db = await stack.Open();
        Assert.Equal(1, await db.QuerySingleAsync<int>("""
            SELECT count(*) FROM pas."PersonalRelationship_A" h
            JOIN pas."PersonalRelationship" r ON r."Id"=h."Id" AND r."EventID"=h."ReplacedBy"
            WHERE r."Id"=@id AND @duplicate IN (h."Reference", h."RelatedReference")
              AND @survivor IN (r."Reference", r."RelatedReference")
            """, new { id = Guid.Parse(link.Id), duplicate, survivor }));
    }
}
