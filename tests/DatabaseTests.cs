using Dapper;
using Npgsql;

namespace PolicyAdmin.AcceptanceTests;

[Collection("Acceptance")]
public class DatabaseTests
{
    [Fact]
    public async Task MigrationsHistoryConcurrencyAndRestore()
    {
        await using var stack = new Database();
        await stack.Start();
        await stack.Migrate("update");
        await using var db = await stack.Open();
        const string history = "SELECT id || dateexecuted::text FROM databasechangelog ORDER BY orderexecuted";
        var applied = (await db.QueryAsync<string>(history)).ToArray();
        const int demoChangesets = 26;
        Assert.Equal(demoChangesets, applied.Length);
        await stack.Migrate("update");
        Assert.Equal(applied, await db.QueryAsync<string>(history));

        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify-schema.sql");
        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify.sql");
        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify-publication.sql");
        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify-questionnaires.sql");
        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify-questionnaire-publication.sql");
        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify-simulation.sql");
        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify-formula-publication.sql");
        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify-quotation.sql");
        await stack.Run("psql", "-Xq", "-U", "pas_local", "-d", "policy_admin", "-f", "/tmp/verify-application.sql");
        await stack.Migrate("rollback-count", $"--count={applied.Length}");
        Assert.True(await db.QuerySingleAsync<bool>("SELECT to_regnamespace('pas') IS NULL"));
        await stack.Migrate("update");
        await Race(stack, db);
        await Restore(stack, db);
    }

    private static async Task Race(Database stack, NpgsqlConnection db)
    {
        const string update = """
            CALL pas."Profile_u"(@request,'tester','update','pas-staff',@revision,@name,'{}','{}',NULL)
            """;
        var revision = await db.QuerySingleAsync<long>(
            """SELECT "Revision" FROM pas."Profile" WHERE "UID"='pas-staff'""");
        await using var first = await stack.Open();
        await using var second = await stack.Open();
        await using var transaction = await first.BeginTransactionAsync();
        await first.ExecuteAsync(update, new { request = "first", revision, name = "First" }, transaction);
        var pid = second.ProcessID;
        var pending = second.ExecuteAsync(update, new { request = "second", revision, name = "Second" });
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!await db.QuerySingleAsync<bool>("SELECT cardinality(pg_blocking_pids(@pid)) > 0", new { pid }))
        {
            if (pending.IsCompleted)
                await pending;
            await Task.Delay(100, deadline.Token);
        }
        await transaction.CommitAsync();
        var error = await Assert.ThrowsAsync<PostgresException>(() => pending);
        Assert.Contains("Stale revision", error.MessageText);
        Assert.Equal("First", await db.QuerySingleAsync<string>(
            """SELECT "DisplayName" FROM pas."Profile" WHERE "UID"='pas-staff'"""));
        Assert.Equal(1, await db.QuerySingleAsync<int>("""SELECT count(*) FROM pas."Profile_A" """));
        Assert.Equal(0, await db.QuerySingleAsync<int>(
            """SELECT count(*) FROM pas."Event" WHERE "RequestID"='second'"""));
    }

    private static async Task Restore(Database stack, NpgsqlConnection db)
    {
        await stack.Run("pg_dump", "-U", "pas_local", "-Fc", "-f", "/tmp/profile.dump", "policy_admin");
        await stack.Run("createdb", "-U", "pas_local", "restored");
        await stack.Run("pg_restore", "-U", "pas_local", "--exit-on-error", "-d", "restored", "/tmp/profile.dump");
        await using var restored = await stack.Open("restored");
        foreach (var table in new[] { "Profile", "Profile_A", "Role", "Role_A", "Event", "Audit",
            "Approval", "Approval_A", "AuthorityLimit", "AuthorityLimit_A", "Customer", "CustomerAddress",
            "Customer_A", "CustomerAddress_A", "CustomerRelationship", "CustomerRelationship_A",
            "PersonalRelationship", "PersonalRelationship_A",
            "CustomerMerge", "CustomerMerge_A", "CustomerAlias", "CustomerAlias_A",
            "UnderwritingAction", "UnderwritingLoading", "UnderwritingTerm", "EvidenceContent" })
        {
            var query = $"SELECT t::text FROM pas.\"{table}\" t ORDER BY 1";
            Assert.Equal(await db.QueryAsync<string>(query), await restored.QueryAsync<string>(query));
        }
    }
}
