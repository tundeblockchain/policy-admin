using System.Net;
using System.Net.Http.Json;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Underwriting;

namespace PolicyAdmin.AcceptanceTests;

public sealed partial class FormulaTests
{
    private sealed partial class Workbench
    {
        private async Task VerifyAttachmentAsync(HttpClient broker)
        {
            var content = Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
            var upload = new
            {
                current.Revision, current.ApplicationRevision, relatedRevision = request,
                fileName = "Synthetic.png", mediaType = "image/png", content
            };
            using var invalid = await admin.PostAsJsonAsync(route + "attach", upload with { content = new byte[1] });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            await SendAsync("attach", upload);
            var attachment = Assert.Single(current.Attachments);
            Assert.Equal(request, attachment.RelatedRevision);
            var input = new { current.Revision, current.ApplicationRevision, relatedRevision = attachment.Revision };
            using var denied = await broker.PostAsJsonAsync(route + "download", input);
            Assert.True(denied.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);
            using var response = await admin.PostAsJsonAsync(route + "download", input);
            response.EnsureSuccessStatusCode();
            Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
            Assert.Equal(content, await response.Content.ReadAsByteArrayAsync());
            Assert.False(current.CanOffer);
        }

        private async Task VerifyReassignmentAsync(HttpClient checker)
        {
            await SendAsync("fetch", new { });
            Assert.True(current.CanReassign);
            var input = new { current.Revision, current.ApplicationRevision, assigneeUid = "pas-staff",
                reason = "Synthetic cover for leave" };
            using var invalid = await admin.PostAsJsonAsync(route + "reassign", input with { assigneeUid = "pas-broker" });
            Assert.False(invalid.IsSuccessStatusCode);
            await SendAsync("reassign", input);
            Assert.False(current.CanWork);
            using var response = await checker.PostAsJsonAsync(route + "fetch", new { });
            response.EnsureSuccessStatusCode();
            Assert.True((await response.Content.ReadFromJsonAsync<Summary>())!.CanWork);
        }

        private async Task VerifyPartialTermsAsync(HttpClient checker)
        {
            var standard = current.AnnualGbp;
            Assert.Equal(standard + 5m, revisedPremium);
            var life = new UnderwritingTermRow(FirstLife, (int)UnderwritingBenefit.Life,
                (int)UnderwritingTermKind.Exclusion, "Fictional exclusion");
            var removal = new UnderwritingTermRow(FirstLife, (int)UnderwritingBenefit.CriticalIllnessAccelerated,
                (int)UnderwritingTermKind.RemoveCriticalIllness, "Omit this optional benefit");
            var input = new
            {
                current.Revision, current.ApplicationRevision, life = FirstLife, outcome = AssessmentOutcome.Excluded,
                reason = "Internal synthetic decision", terms = new[] { life, removal }
            };
            using var invalid = await admin.PostAsJsonAsync(route + "decide",
                input with { terms = new[] { removal with { Benefit = life.Benefit } } });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            await SendAsync("decide", input);
            Assert.False(current.CanOffer);
            var pending = Assert.Single(current.Lives).PendingApproval;
            Assert.NotNull(pending);
            using var approval = await checker.PostAsJsonAsync(route + "approve", new
            {
                current.Revision, current.ApplicationRevision, relatedRevision = pending, reason = "Reviewed exclusions"
            });
            approval.EnsureSuccessStatusCode();
            await SendAsync("fetch", new { });
            Assert.True(current.CanOffer);
            Assert.True(current.AnnualGbp < standard);
            Assert.Contains(life, current.Terms);
            Assert.Contains(removal, current.Terms);
        }
    }
}
