using Dapper;
using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public sealed class AdministrationTests
{
    [Fact]
    public async Task VerifiedGrantRevocationAuditAndConcurrentAdministratorProtection()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        var login = await stack.CreateLogin();
        await stack.Grant();
        await RepositoryChecks.VerifyProfiles(login);
        using var api = new Api(login, true);
        await api.Expect("/health/ready", HttpStatusCode.OK, true);
        using var admin = api.DemoClient("pas-admin");
        using var staff = api.DemoClient("pas-staff");

        const string users = "/api/admin/users", roles = "/api/admin/roles";
        var list = await admin.GetFromJsonAsync<ManagedUser[]>(users);
        var sam = list!.Single(u => u.Uid == "pas-staff");
        var jamie = list!.Single(u => u.Uid == "pas-admin");
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync(users)).StatusCode);
        var create = new RoleChange("Reader", ["users.fetch"], null);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsJsonAsync(roles, create)).StatusCode);
        var assignment = new Assignment(sam.Uid, ["Staff", "Reader"], true, sam.Revision);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(users, assignment)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(users, assignment)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync(users)).StatusCode);
        var profile = await staff.GetFromJsonAsync<AccessProfile>("/api/me");
        Assert.Contains("users.fetch", profile!.Permissions);
        Assert.Contains("internal.view", profile.Permissions);
        var catalog = await admin.GetFromJsonAsync<Catalog>(roles);
        var reader = catalog!.Roles.Single(r => r.Name == "Reader");
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(roles, reader with { Permissions = [] })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync(users)).StatusCode);
        var deactivate = new Assignment(jamie.Uid, jamie.Roles, false, jamie.Revision);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(users, deactivate)).StatusCode);
        var current = (await admin.GetFromJsonAsync<ManagedUser[]>(users))!.Single(u => u.Uid == sam.Uid);
        var elevate = new Assignment(current.Uid, ["System Administrator"], true, current.Revision);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PutAsJsonAsync(users, elevate)).StatusCode);
        var second = (await staff.GetFromJsonAsync<ManagedUser[]>(users))!.Single(u => u.Uid == sam.Uid);
        var removeSecond = elevate with { Revision = second.Revision, Active = false };
        var both = await Task.WhenAll(admin.PutAsJsonAsync(users, deactivate), staff.PutAsJsonAsync(users, removeSecond));
        Assert.Single(both, x => x.StatusCode == HttpStatusCode.NoContent);
        Assert.Single(both, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = await stack.Open();
        const string audit = """
            SELECT e."Actor" FROM pas."Role" r
            JOIN pas."Role_A" old ON old."Name" = r."Name" AND old."ReplacedBy" = r."EventID"
            JOIN pas."Event" e ON e."EventID" = r."EventID"
            JOIN pas."Audit" a ON a."EventID" = e."EventID"
            WHERE r."Name" = 'Reader' AND e."Operation" = 'role.update'
              AND a."UID" = 'role:Reader' AND a."Field" = 'Permissions'
              AND a."Before" = '{users.fetch}' AND a."After" = '{}'
              AND a."ChangedBy" = e."Actor" AND r."ChangedBy" = e."Actor"
            """;
        Assert.Equal("admin@example.test", await db.QuerySingleAsync<string>(audit));
        Assert.Equal(1, await db.QuerySingleAsync<int>("""
            SELECT count(*) FROM pas."Profile"
            WHERE "Enabled" AND 'System Administrator' = ANY("Roles")
            """));
    }

    private sealed record Catalog(ManagedRole[] Roles);
}
