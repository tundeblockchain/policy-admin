using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Underwriting;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private sealed partial class Workbench(HttpClient admin, string reference)
    {
        private const int FirstLife = 1;
        private readonly string route = $"/api/applications/{reference}/underwriting/";
        private sealed record Evidence(int Revision, bool NeedsReview, int Reminders);
        private sealed record Summary(int Revision, int ApplicationRevision, bool CanClaim, bool CanOffer,
            bool CanAccept, bool Accepted, decimal? AnnualGbp, DateTimeOffset? ExpiresAt,
            Evidence[] Evidence, UnderwritingLife[] Lives, UnderwritingHistory[] History,
            UnderwritingTermRow[] Terms, EvidenceAttachment[] Attachments, bool CanWork, bool CanReassign);
        private Summary current = null!;
        private decimal? revisedPremium;
        private int request;

        private async Task SendAsync(string action, object input)
        {
            using var result = await admin.PostAsJsonAsync(route + action, input);
            Assert.True(result.IsSuccessStatusCode, $"{action} returned {result.StatusCode}");
            current = (await result.Content.ReadFromJsonAsync<Summary>())!;
        }

        private async Task ClaimAsync()
        {
            await SendAsync("fetch", new { });
            if (current.CanClaim)
                await SendAsync("claim", new { current.Revision, current.ApplicationRevision });
        }

        private object EvidenceUpdate() => new
        {
            current.Revision, current.ApplicationRevision, relatedRevision = request, reason = "Synthetic evidence"
        };

        internal async Task RequestEvidenceAsync(HttpClient broker)
        {
            using var denied = await broker.PostAsJsonAsync(route + "fetch", new { });
            Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
            await VerifyRestrictedQueueAsync(broker);
            await ClaimAsync();
            var input = new
            {
                current.Revision, current.ApplicationRevision, life = FirstLife, category = EvidenceCategory.MedicalReport,
                dueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)), reason = "Fictional report"
            };
            await SendAsync("request", input);
            request = Assert.Single(current.Evidence).Revision;
            using var stale = await admin.PostAsJsonAsync(route + "request", input);
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
            await SendAsync("remind", EvidenceUpdate());
            Assert.Equal(1, Assert.Single(current.Evidence).Reminders);
            Assert.False(current.CanOffer);
            await VerifyWorkItemAsync(admin, reference, evidenceCount: 1, pending: false);
            await VerifyAttachmentAsync(broker);
        }

        internal async Task ReviewEvidenceAsync()
        {
            await ClaimAsync();
            Assert.True(Assert.Single(current.Evidence).NeedsReview);
            await SendAsync("review", EvidenceUpdate());
            Assert.False(Assert.Single(current.Evidence).NeedsReview);
            await SendAsync("receive", EvidenceUpdate());
            Assert.Empty(current.Evidence);
            Assert.False(current.CanOffer);
        }

        internal async Task VerifyOverrideAsync(HttpClient checker)
        {
            const string roles = "/api/admin/roles";
            var role = (await admin.GetFromJsonAsync<RoleList>(roles))!.Roles.Single(r => r.Name == "QuoteCalculator");
            var reviewer = new RoleChange(role.Name, [.. role.Permissions, "applications.manage", "medical.fetch",
                "underwriting.manage", "approvals.fetch", "approvals.approve", "approvals.submit"], role.Revision);
            (await admin.PutAsJsonAsync(roles, reviewer)).EnsureSuccessStatusCode();

            // Replacing a postponement with rated terms must wait for an independent decision.
            var loading = new UnderwritingLoadingRow(FirstLife, (int)UnderwritingBenefit.Life,
                (int)LoadingKind.FixedGbp, 5m);
            await SendAsync("decide", new
            {
                current.Revision, current.ApplicationRevision, life = FirstLife, outcome = AssessmentOutcome.Rated,
                reason = "Fictional revised terms", loadings = new[] { loading }
            });
            var pending = Assert.Single(current.Lives).PendingApproval;
            Assert.NotNull(pending);
            Assert.False(current.CanOffer);
            await VerifyWorkItemAsync(admin, reference, evidenceCount: 0, pending: true);
            var proposal = Assert.Single(current.History, item => item.Revision == pending);
            Assert.Equal(loading, Assert.Single(proposal.Loadings));
            var input = new { current.Revision, current.ApplicationRevision, relatedRevision = pending,
                reason = "Independent synthetic review" };
            using var own = await admin.PostAsJsonAsync(route + "approve", input);
            Assert.Equal(HttpStatusCode.Forbidden, own.StatusCode);
            using var approved = await checker.PostAsJsonAsync(route + "approve", input);
            approved.EnsureSuccessStatusCode();
            await SendAsync("fetch", new { });
            Assert.True(current.CanOffer);
            Assert.Null(Assert.Single(current.Lives).PendingApproval);
            revisedPremium = current.AnnualGbp;
            Assert.NotNull(revisedPremium);
            await VerifyReassignmentAsync(checker);
        }

        internal async Task PresentOfferAsync(HttpClient checker)
        {
            await ClaimAsync();
            Assert.True(current.CanOffer);
            await VerifyPartialTermsAsync(checker);
            var now = DateTimeOffset.UtcNow;
            await SendAsync("offer", new { current.Revision, current.ApplicationRevision });
            Assert.True(current.AnnualGbp > 0);
            Assert.Equal(2, current.Terms.Length);
            Assert.InRange(current.ExpiresAt!.Value, now.AddDays(30).AddSeconds(-1), DateTimeOffset.UtcNow.AddDays(30));
        }

        internal async Task AcceptOfferAsync()
        {
            // A fresh read after medical access is revoked must retain only the offer.
            var annual = current.AnnualGbp;
            await SendAsync("fetch", new { });
            Assert.Empty(current.Lives);
            Assert.Empty(current.History);
            Assert.Empty(current.Attachments);
            Assert.Equal(2, current.Terms.Length);
            Assert.Empty(current.Evidence);
            Assert.True(current.CanAccept);
            Assert.Equal(annual, current.AnnualGbp);
            using var missing = await admin.PostAsJsonAsync(route + "accept",
                new { current.Revision, current.ApplicationRevision, consent = false });
            Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
            await SendAsync("accept", new { current.Revision, current.ApplicationRevision, consent = true });
            Assert.True(current.Accepted);
            Assert.False(current.CanAccept);
            await VerifyRestrictedQueueAsync(admin);
            using var repeat = await admin.PostAsJsonAsync(route + "accept",
                new { current.Revision, current.ApplicationRevision, consent = true });
            Assert.Equal(HttpStatusCode.Conflict, repeat.StatusCode);
        }
    }
}
