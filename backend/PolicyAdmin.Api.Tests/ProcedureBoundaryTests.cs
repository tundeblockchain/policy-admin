using System.Text.RegularExpressions;
using Xunit;

namespace PolicyAdmin.Api.Tests;

public sealed class ProcedureBoundaryTests
{
    // Scan application sources only. Integration fixtures verify the underlying database independently.
    private static readonly Regex InlineSql = new(
        """(?ix) CommandType\s*\.\s*Text\b | [";]\s*(?:SELECT|INSERT\s+INTO|UPDATE|DELETE\s+FROM|CALL|FETCH|CLOSE|WITH|EXECUTE|CREATE|ALTER|DROP|TRUNCATE)\s+\S""",
        RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    [Fact]
    public void ApplicationDoesNotEmbedSqlStatements()
    {
        var backend = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        foreach (var project in new[] { "PolicyAdmin.Api", "PolicyAdmin.Service", "PolicyAdmin.Repository" })
        {
            var folder = Path.Combine(backend, project);
            var sources = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Where(path => !Path.GetRelativePath(folder, path).Split(Path.DirectorySeparatorChar)
                    .Any(part => part is "bin" or "obj")).ToArray();
            Assert.NotEmpty(sources);
            foreach (var path in sources)
                Assert.False(InlineSql.IsMatch(File.ReadAllText(path)),
                    $"Use CommandType.StoredProcedure in {Path.GetRelativePath(backend, path)}");
        }
    }

    [Theory]
    [InlineData("const string sql = \"FETCH ALL FROM proposals; CLOSE proposals\";")]
    [InlineData("new CommandDefinition(\"SELECT pg_advisory_xact_lock(24)\")")]
    [InlineData("command.CommandType = CommandType.Text;")]
    public void DetectsDirectCommands(string example) => Assert.Matches(InlineSql, example);
}
