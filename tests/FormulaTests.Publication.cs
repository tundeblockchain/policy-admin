using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private const string FormulaQueue = "/api/formula-publications";
    private sealed record Attempt(Guid Id, Guid VersionId, long Revision, string Status, DateOnly? EffectiveTo);

    private static async Task PublishVersionAsync(HttpClient maker, HttpClient checker, string kind,
        Guid versionId, DateOnly? start = null)
    {
        var formula = kind == "Formula";
        var queue = formula ? FormulaQueue : "/api/publications";
        using var submission = formula
            ? await maker.PostAsJsonAsync(queue, new { formulaVersionId = versionId, effectiveFrom = start })
            : await maker.PostAsJsonAsync(queue, new { kind, versionId });
        Assert.Equal(HttpStatusCode.NoContent, submission.StatusCode);
        var row = (await checker.GetFromJsonAsync<Attempt[]>(queue))!.Single(r => r.VersionId == versionId);
        Assert.Equal("Pending", row.Status);
        var action = $"{queue}/{row.Id}/approve";
        var command = new { row.Revision };
        Assert.Equal(HttpStatusCode.Forbidden, (await maker.PostAsJsonAsync(action, command)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await checker.PostAsJsonAsync(action, command)).StatusCode);
    }

    private static async Task VerifyFormulaPublicationAsync(HttpClient maker, HttpClient checker,
        HttpClient broker, Guid current, Guid proposed)
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(FormulaQueue)).StatusCode);
        var successor = Start.AddMonths(1);
        await PublishVersionAsync(maker, checker, "Formula", current, Start);
        await PublishVersionAsync(maker, checker, "Formula", proposed, successor);
        var history = (await checker.GetFromJsonAsync<Attempt[]>(FormulaQueue))!;
        Assert.All(history, row => Assert.Equal("Published", row.Status));
        Assert.Equal(successor, history.Single(r => r.VersionId == current).EffectiveTo);
        Assert.Null(history.Single(r => r.VersionId == proposed).EffectiveTo);
    }
}
