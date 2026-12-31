using Dapper;
using PolicyAdmin.Repository.Models;
using System.Net;
using System.Net.Http.Json;
using static PolicyAdmin.AcceptanceTests.CustomerFixture;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class CustomerMergeTests
{
    [Fact]
    public async Task SeparateBrokeragesAndSubsequentMovesPreventMerge()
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
        var alternate = Example with { Address = Example.Address with { Line1 = "99 Example Road" } };
        var duplicate = await Register(staff, alternate);
        var compare = $"{Merges}/compare?survivor={survivor}&duplicate={duplicate}";
        await using var db = await stack.Open();
        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-a', "AssignedSubject"='pas-broker';
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-b', "AssignedSubject"='pas-broker-b'
            WHERE "Reference"=@duplicate
            """, new { duplicate });
        Assert.Equal(HttpStatusCode.Conflict, (await admin.GetAsync(compare)).StatusCode);
        await db.ExecuteAsync("""
            UPDATE pas."Customer" SET "BrokerageId"='demo-brokerage-a', "AssignedSubject"='pas-broker'
            """);
        var fields = (await admin.GetFromJsonAsync<Comparison>(compare))!;
        var choices = new Dictionary<string, string> { [Residential] = "survivor" };
        var input = new { survivor, duplicate, choices, fields.SurvivorRevision, fields.DuplicateRevision };
        Assert.Equal(HttpStatusCode.NoContent, await Post(admin, Merges, input));
        var pending = await Request(staff);
        Assert.True(pending.CanDecide);
        var move = new AddressRequest(Example.Address with { Line1 = "20 New Road" }, new DateOnly(2026, 1, 1));
        Assert.Equal(HttpStatusCode.NoContent, await Post(staff, $"{Route}/{duplicate}/addresses", move));
        Assert.Equal(HttpStatusCode.Conflict, await Post(admin, Merges, input));
        var stale = await Request(staff);
        Assert.Null(stale.Comparison);
        Assert.False(stale.CanDecide);
        var approve = $"{Merges}/{pending.Id}/approve";
        Assert.Equal(HttpStatusCode.Conflict, await Post(staff, approve, new { pending.Revision }));
        Assert.Equal(2, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."Customer" """));
        Assert.Equal(0, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."CustomerAlias" """));
        Assert.Equal(0, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."Customer_A" """));
    }
}
