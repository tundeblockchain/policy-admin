using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Quotations;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private const string FormulaQueue = "/api/formula-publications";
    private const string Quotes = "/api/quotes";
    private sealed record Attempt(Guid Id, Guid VersionId, long Revision, string Status, DateOnly? EffectiveTo);
    private sealed record RoleList(ManagedRole[] Roles);
    private sealed record Benefit(string BenefitCode, string CoverBand, string AnnualRate);
    private sealed record Breakdown(Benefit[] Benefits);
    private sealed record PricedQuote(string Reference, Breakdown Breakdown);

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
        await VerifyQuotesAsync(maker, checker, broker, successor);
    }

    private static async Task VerifyQuotesAsync(HttpClient admin, HttpClient staff, HttpClient broker,
        DateOnly successor)
    {
        const string users = "/api/admin/users";
        var profiles = (await admin.GetFromJsonAsync<ManagedUser[]>(users))!;
        var applicant = profiles.Single(user => user.Uid == "pas-staff");
        var role = new RoleChange("QuoteCalculator", ["quotes.calculate"], null);
        (await admin.PostAsJsonAsync("/api/admin/roles", role)).EnsureSuccessStatusCode();
        var assignment = new Assignment(applicant.Uid, [.. applicant.Roles, role.Name], true, applicant.Revision);
        (await admin.PutAsJsonAsync(users, assignment)).EnsureSuccessStatusCode();
        var quote = new QuoteRequest("Quick", successor.AddDays(-1), new(false, Start.AddYears(-36)),
            25, "Monthly", 250000m, CriticalIllness: "CriticalIllnessAccelerated", CriticalIllnessGbp: 50000m);
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.PostAsJsonAsync(Quotes, quote)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await broker.GetAsync(Quotes)).StatusCode);
        using var previous = await staff.PostAsJsonAsync(Quotes, quote);
        previous.EnsureSuccessStatusCode();
        var first = (await previous.Content.ReadFromJsonAsync<QuoteResponse>())!;
        Assert.StartsWith("QUO-", first.Reference);
        Assert.Equal(350m, first.AnnualGbp);
        Assert.Null(first.Breakdown);
        using var next = await staff.PostAsJsonAsync(Quotes, quote with { ProposedStartDate = successor });
        next.EnsureSuccessStatusCode();
        var second = (await next.Content.ReadFromJsonAsync<QuoteResponse>())!;
        Assert.NotEqual(first.Reference, second.Reference);
        Assert.Equal(360m, second.AnnualGbp);
        Assert.Equal(30m, second.LastInstalmentGbp);
        await VerifyQuickHistoryAsync(staff, first, second);
        await VerifyLinkedQuoteAsync(admin, staff, broker, quote);
    }

    private static async Task VerifyLinkedQuoteAsync(HttpClient admin, HttpClient staff, HttpClient broker,
        QuoteRequest quote)
    {
        var registration = new RegistrationRequest(new IndividualDetails(
            new PersonalDetails("Dr", "Morgan", "Example", Start.AddYears(-36), "British", "UK", "UK"),
            new EmploymentDetails("Designer", "Employed", null),
            new ContactDetails("morgan@example.test", null, null, "Email", true, false, null, null)),
            new PostalAddress("11 Example Road", null, "Town", null, "ZZ1 1ZZ", "UK"), new DateOnly(2025, 1, 1));
        using var created = await staff.PostAsJsonAsync("/api/customers", registration);
        created.EnsureSuccessStatusCode();
        var customer = (await created.Content.ReadFromJsonAsync<CustomerReference>())!;
        var full = quote with { Kind = "Full", FirstLife = new(false, null, customer.Reference) };
        using var priced = await admin.PostAsJsonAsync(Quotes, full);
        priced.EnsureSuccessStatusCode();
        var lower = (await priced.Content.ReadFromJsonAsync<PricedQuote>())!;
        Assert.All(lower.Breakdown.Benefits, b => Assert.Equal("A", b.CoverBand));
        Assert.Equal("0.92", lower.Breakdown.Benefits.Single(b => b.BenefitCode == "Life").AnnualRate);
        using var higher = await admin.PostAsJsonAsync(Quotes, full with { LifeCoverGbp = 250001m });
        higher.EnsureSuccessStatusCode();
        var upper = (await higher.Content.ReadFromJsonAsync<PricedQuote>())!;
        var benefits = upper.Breakdown.Benefits;
        Assert.Equal("B", benefits.Single(b => b.BenefitCode == "Life").CoverBand);
        Assert.Equal("A", benefits.Single(b => b.BenefitCode == "CriticalIllnessAccelerated").CoverBand);

        // A broker allowed to quote still cannot discover another scope's customer.
        const string roles = "/api/admin/roles";
        var role = (await admin.GetFromJsonAsync<RoleList>(roles))!.Roles.Single(r => r.Name == "Broker");
        var change = new RoleChange(role.Name, [.. role.Permissions, "quotes.calculate"], role.Revision);
        (await admin.PutAsJsonAsync(roles, change)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await broker.PostAsJsonAsync(Quotes, quote)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await broker.PostAsJsonAsync(Quotes, full)).StatusCode);
        await VerifyQuoteRevisionsAsync(admin, broker, full, lower.Reference);
    }
}
