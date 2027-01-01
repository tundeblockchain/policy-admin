using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Questionnaires;
using PolicyAdmin.Service.Underwriting;
using Xunit;

namespace PolicyAdmin.Api.Tests.Underwriting;

public sealed class ApplicationAssessmentTests
{
    private static readonly QuestionnaireRow Form = new(Guid.NewGuid(), Guid.NewGuid(),
        [new("flag", 1, "Fictional flag?", "YesNo", true, [], null, null, null),
         new("detail", 2, "Details", "Text", false, [], null, "flag", "No")], "Maker", DateTime.UnixEpoch);
    private static readonly QuestionnairePublicationRow Published = new(Guid.NewGuid(), Form.QuestionnaireVersionId,
        Guid.NewGuid(), "Published", "maker", "Maker", "Checker", 1, null, "Checker", DateTime.UnixEpoch);

    private static RuleVersionRow Version(params string[] outcomes) =>
        new(Form.QuestionnaireVersionId, Published.RuleVersionId, outcomes.Select((outcome, position) =>
            new RuleRow($"rule{position}", position, "flag", "Equal", "Yes", outcome,
                $"Fictional reason {position}")).ToArray(), "Maker", DateTime.UnixEpoch);

    private static ApplicationLifeRow? Submit(RuleVersionRow version, params QuestionnairePublicationRow[] rows) =>
        ApplicationAssessment.AssessSubmission(new QuestionnaireService(), Guid.NewGuid(), (int)LifePosition.Second,
            Form, [new("flag", 0, ["Yes"]), new("detail", 0, ["hidden"])], rows, [version]);

    [Theory]
    [InlineData("Accept", 1)]
    [InlineData("Rated", 2)]
    [InlineData("Excluded", 3)]
    [InlineData("EvidenceRequired", 4)]
    [InlineData("Refer", 5)]
    [InlineData("Postponed", 6)]
    [InlineData("Decline", 7)]
    public void AuthoredOutcomesProduceStableStorageCodes(string outcome, int code)
    {
        var result = Assert.IsType<ApplicationLifeRow>(Submit(Version(outcome), Published));
        Assert.Equal((int)LifePosition.Second, result.Life);
        Assert.Equal(Published.RuleVersionId, result.RuleVersionId);
        Assert.Equal(code, result.Outcome);
        Assert.Equal(code, Assert.Single(result.Matches).Outcome);
        Assert.Equal("flag", Assert.Single(result.Answers).FieldCode);
        Assert.True(result.Declaration && result.Consent);
    }

    [Fact]
    public void RetainsAllReasonsWhenRecommendationsConflict()
    {
        var result = Submit(Version("Rated", "Excluded"), Published)!;
        Assert.Equal((int)AssessmentOutcome.Referred, result.Outcome);
        Assert.Equal((int)AssessmentDisposition.ManualReview, result.Disposition);
        Assert.Equal(["Fictional reason 0", "Fictional reason 1"], result.Matches.Select(match => match.Reason));
    }

    [Fact]
    public void RefusesUnknownOutcomesAndMissingLatestDefinitions()
    {
        Assert.Null(Submit(Version("Unknown"), Published));
        Assert.Null(Submit(Version("3"), Published));
        Assert.Null(Submit(Version("Accept"), Published with { Status = "Pending" }));
        Assert.Null(Submit(Version("Accept"), Published, Published with { RuleVersionId = Guid.NewGuid(), Revision = 2 }));
    }
}
