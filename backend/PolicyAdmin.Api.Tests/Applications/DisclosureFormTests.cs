using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Applications;
using PolicyAdmin.Service.Questionnaires;
using PolicyAdmin.Service.Underwriting;
using Xunit;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed class DisclosureFormTests
{
    private const int First = (int)LifePosition.First, Second = (int)LifePosition.Second;
    private static readonly SimulationAnswerRow[] Sensitive = [new("history", 0, ["Yes"]), new("detail", 0, ["Test"])];
    private static readonly ApplicationRevisionRow Submitted = new(3, Guid.NewGuid(),
        [Assessed(First), Assessed(Second)], "staff", DateTimeOffset.UnixEpoch);
    private readonly DisclosureForm form;

    public DisclosureFormTests()
    {
        var row = new QuestionnaireRow(Guid.NewGuid(), Guid.NewGuid(),
            [new("history", 1, "History?", "YesNo", true, [], null, null, null),
             new("detail", 2, "Detail", "Text", true, [], null, "history", "Yes"),
             new("proof", 3, "Proof", "Attachment", false, [], null, "history", "Yes")],
            "staff", DateTime.UnixEpoch);
        var version = QuestionnaireCatalogService.MapFields(row.ProductVersionId, row.QuestionnaireVersionId, row.Fields);
        form = new(new QuestionnaireService(), version!, row, [First, Second]);
    }

    private static ApplicationLifeRow Assessed(int life) =>
        new(life, Sensitive, true, true, Guid.NewGuid(), (int)AssessmentOutcome.Declined,
            (int)AssessmentDisposition.ManualReview, []);

    [Fact]
    public void RestrictedHistoryNeverRevealsSavedBranchesOrAssessments()
    {
        var view = form.Render([Submitted], false, null);
        Assert.False(view.CanViewAnswers);
        Assert.False(view.CanSubmit);
        Assert.Empty(Assert.Single(view.Submissions).Assessments);
        Assert.All(view.Lives, life =>
        {
            Assert.Empty(life.Answers);
            Assert.Equal("history", Assert.Single(life.Visible).FieldCode);
            Assert.Equal("history", Assert.Single(life.Issues).Code);
        });
        var internalView = form.Render([Submitted], true, null);
        Assert.All(internalView.Lives, life => Assert.Equal(2, life.Answers.Count));
        Assert.All(Assert.Single(internalView.Submissions).Assessments, result =>
        {
            Assert.Equal("Declined", result.Outcome);
            Assert.True(result.ManualReview);
        });
    }

    [Fact]
    public void RestrictedPreviewUsesOnlyEnteredAnswers()
    {
        var request = new DisclosureRequest(Submitted.Revision, First, [new("history", 0, ["Yes"])]);
        var view = form.Render([Submitted], false, request);
        var first = view.Lives.Single(l => l.Life == First);
        Assert.Single(first.Answers);
        Assert.Equal("detail", Assert.Single(first.Issues).Code);
        Assert.Empty(view.Lives.Single(l => l.Life == Second).Answers);
    }

    [Fact]
    public void AmendmentRequiresFreshConsentForChangedLifeAndPreservesOriginalSubmission()
    {
        QuestionAnswer[] changed = [new("history", 0, ["No"]), new("detail", 0, ["Hidden"])];
        var request = new DisclosureRequest(Submitted.Revision, First, changed);
        var lives = form.ReplaceLife(Submitted, request)!;
        Assert.All(lives, life => Assert.Null(life.Outcome));
        Assert.False(lives[0].Consent);
        Assert.False(lives[0].Declaration);
        Assert.Single(lives[0].Answers);
        Assert.True(lives[1].Consent && lives[1].Declaration);
        var draft = Submitted with { Revision = Submitted.Revision + 1, SubmissionId = null, Lives = lives };
        Assert.False(form.CanSubmit(draft));
        var confirmed = request with { Consented = true, Declared = true, Revision = draft.Revision };
        Assert.True(form.CanSubmit(draft with { Lives = form.ReplaceLife(draft, confirmed)! }));
        Assert.All(Submitted.Lives, life => Assert.NotNull(life.Outcome));
    }

    [Fact]
    public void AllowsIncompleteDraftButRejectsInvalidOrUnverifiedValues()
    {
        var request = new DisclosureRequest(0, First, [new("history", 0, ["Yes"])], true, true);
        var partial = form.ReplaceLife(null, request)!;
        Assert.False(form.CanSubmit(Submitted with { SubmissionId = null, Lives = [.. partial, Assessed(Second)] }));
        Assert.Null(form.ReplaceLife(null, request with { Answers = [new("history", 0, ["Unknown"])] }));
        Assert.Null(form.ReplaceLife(null, request with
        {
            Answers = [.. request.Answers!, new("proof", 0, [Guid.NewGuid().ToString()])]
        }));
    }
}
