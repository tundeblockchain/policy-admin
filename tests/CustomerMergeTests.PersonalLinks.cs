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

    [Fact]
    public async Task OverlappingPersonalLinksBlockComparisonAndLaterChangesInvalidateReview()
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
        var relative = await Register(staff, Example with
        {
            Details = Example.Details with { Personal = Example.Details.Personal with { GivenNames = "Taylor" } }
        });
        var compare = $"{Merges}/compare?survivor={survivor}&duplicate={duplicate}";
        var boundary = new DateOnly(2026, 1, 1);
        var parent = new PersonalLinks.Input(relative, "Parent", boundary.AddYears(-1));
        var inverse = new PersonalLinks.Input(duplicate, "Child", boundary);
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Add(staff, survivor, parent));
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Add(staff, relative, inverse));
        Assert.Equal(HttpStatusCode.Conflict, (await admin.GetAsync(compare)).StatusCode);

        // Half-open periods that meet on the same date can be safely combined.
        var original = Assert.Single(await PersonalLinks.Read(staff, survivor));
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Amend(staff, survivor,
            original with { EffectiveUntilExclusive = boundary }));
        var fields = (await admin.GetFromJsonAsync<Comparison>(compare))!;
        var choices = fields.Fields.ToDictionary(name => name, _ => "survivor");
        var input = new { survivor, duplicate, choices, fields.SurvivorRevision, fields.DuplicateRevision };
        Assert.Equal(HttpStatusCode.NoContent, await Post(admin, Merges, input));
        var pending = await Request(staff);
        Assert.True(pending.CanDecide);

        // Change a date from the relative's view without creating another overlap.
        var current = Assert.Single(await PersonalLinks.Read(staff, relative), row => row.RelatedReference == duplicate);
        Assert.Equal(HttpStatusCode.NoContent, await PersonalLinks.Amend(staff, relative,
            current with { EffectiveFrom = boundary.AddDays(1) }));
        Assert.False((await Request(staff)).CanDecide);
        Assert.Equal(HttpStatusCode.Conflict, await Post(staff, $"{Merges}/{pending.Id}/approve", new { pending.Revision }));
        Assert.Equal(boundary.AddDays(1), Assert.Single(await PersonalLinks.Read(staff, duplicate)).EffectiveFrom);
        Assert.Equal(boundary, Assert.Single(await PersonalLinks.Read(staff, survivor)).EffectiveUntilExclusive);
        await using var db = await stack.Open();
        Assert.Equal(0, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."CustomerAlias" """));
    }
}
