using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Questionnaires;
using PolicyAdmin.Service.Underwriting;
using Xunit;

namespace PolicyAdmin.Api.Tests.Underwriting;

public sealed class LifeAssessmentTests
{
    private static readonly QuestionnaireVersion Form = new(Guid.NewGuid(), Guid.NewGuid(),
        [new("flag", 1, "Fictional flag?", QuestionKind.YesNo, true, [])]);
    private static readonly LifeAssessmentService Service = new(new QuestionnaireService());
    private static readonly LifeSubmission First = new(Guid.NewGuid(), LifePosition.First, Form.ProductVersionId,
        Form.QuestionnaireVersionId, [new("flag", 0, ["Yes"])]);

    private static AssessmentRules Rules(params AssessmentOutcome[] outcomes) =>
        new(Form.QuestionnaireVersionId, Guid.NewGuid(), outcomes.Select((outcome, index) =>
            new AssessmentRule($"rule{index}", index, "flag", RuleOperator.Equal, "Yes", outcome,
                $"Synthetic reason {index}")).ToArray());

    private static QuestionnairePublicationRow Publication(AssessmentRules rules, long revision) =>
        new(Guid.NewGuid(), rules.QuestionnaireVersionId, rules.RuleVersionId, "Published", "maker", "Maker",
            "Checker", revision, null, "checker", DateTime.UnixEpoch);

    [Fact]
    public void AssessesEachConfiguredOutcomeWithItsReasonAndVersion()
    {
        foreach (var outcome in Enum.GetValues<AssessmentOutcome>())
        {
            var rules = Rules(outcome);
            var result = Service.AssessLife(First, Form, rules);
            Assert.Empty(result.Issues);
            var assessment = Assert.IsType<LifeAssessment>(result.Assessment);
            Assert.Equal(outcome, assessment.Outcome);
            Assert.Equal(rules.RuleVersionId, assessment.RuleVersionId);
            Assert.Equal(Form.QuestionnaireVersionId, assessment.QuestionnaireVersionId);
            Assert.Equal(Form.ProductVersionId, assessment.ProductVersionId);
            Assert.Equal(First.SubmissionId, assessment.SubmissionId);
            Assert.Equal(new MatchedRule("rule0", outcome, "Synthetic reason 0"), Assert.Single(assessment.Matches));
        }
    }

    [Fact]
    public void SeparateLivesNeverShareMatchesAndUnmatchedAnswersRefer()
    {
        var rules = Rules(AssessmentOutcome.Standard);
        var second = First with { Life = LifePosition.Second, Answers = [new("flag", 0, ["No"])] };
        var one = Service.AssessLife(First, Form, rules).Assessment!;
        var two = Service.AssessLife(second, Form, rules).Assessment!;
        Assert.Equal(LifePosition.First, one.Life);
        Assert.Equal(LifePosition.Second, two.Life);
        Assert.Equal(AssessmentOutcome.Standard, one.Outcome);
        Assert.Single(one.Matches);
        Assert.Equal(AssessmentOutcome.Referred, two.Outcome);
        Assert.Empty(two.Matches);
        Assert.Equal(AssessmentDisposition.ManualReview, two.Disposition);
    }

    [Fact]
    public void DeclinesAreRecordedButRequireManualReviewByDefault()
    {
        var automatic = new LifeAssessmentService(new QuestionnaireService(), automaticDecline: true);
        var rules = Rules(AssessmentOutcome.Referred, AssessmentOutcome.Declined, AssessmentOutcome.Rated);
        var assessment = Service.AssessLife(First, Form, rules).Assessment!;
        Assert.Equal(AssessmentOutcome.Declined, assessment.Outcome);
        Assert.Equal(AssessmentDisposition.ManualReview, assessment.Disposition);
        Assert.Equal(AssessmentDisposition.Recorded, automatic.AssessLife(First, Form, rules).Assessment!.Disposition);
    }

    [Fact]
    public void ConflictsReferWithAllMatchedRulesInPositionOrder()
    {
        var rules = Rules(AssessmentOutcome.Postponed, AssessmentOutcome.Excluded, AssessmentOutcome.Rated);
        var reversed = rules with { Rules = rules.Rules.Reverse().ToArray() };
        var assessment = Service.AssessLife(First, Form, reversed).Assessment!;
        Assert.Equal(AssessmentOutcome.Referred, assessment.Outcome);
        Assert.Equal(AssessmentDisposition.ManualReview, assessment.Disposition);
        Assert.Equal(rules.Rules.Select(r => r.Code), assessment.Matches.Select(m => m.Code));
    }

    [Fact]
    public void AmendmentsUseLatestCompatiblePublicationWithoutChangingPriorAssessment()
    {
        var original = Rules(AssessmentOutcome.Standard);
        var updated = Rules(AssessmentOutcome.EvidenceRequired);
        var other = updated with { QuestionnaireVersionId = Guid.NewGuid(), RuleVersionId = Guid.NewGuid() };
        var first = Publication(original, 1);
        var before = Service.AssessSubmission(First, Form, [first], [original]).Assessment!;
        var amendment = First with { SubmissionId = Guid.NewGuid() };
        QuestionnairePublicationRow[] rows = [Publication(updated, 2), Publication(other, 3), first,
            Publication(original, 4) with { Status = "Pending" }];
        var after = Service.AssessSubmission(amendment, Form, rows, [original, updated, other]).Assessment!;
        Assert.Equal(updated.RuleVersionId, after.RuleVersionId);
        Assert.Equal(AssessmentOutcome.EvidenceRequired, after.Outcome);
        Assert.Equal(original.RuleVersionId, before.RuleVersionId);
        Assert.Equal(AssessmentOutcome.Standard, before.Outcome);
        Assert.NotEqual(before.SubmissionId, after.SubmissionId);
        Assert.Null(Service.AssessSubmission(amendment, Form, rows, [original]).Assessment);
        Assert.Null(Service.AssessSubmission(amendment, Form, [], [updated]).Assessment);
    }

    [Fact]
    public void AmbiguousRuleDefinitionsRequireConfigurationReview()
    {
        var rules = Rules(AssessmentOutcome.Standard);
        var result = Service.AssessSubmission(First, Form, [Publication(rules, 1)], [rules, rules]);
        Assert.Null(result.Assessment);
        Assert.Equal(QuestionnaireIssueKind.Rules, Assert.Single(result.Issues).Kind);
    }

    [Fact]
    public void RejectsStaleConfigurationUnknownCodesAndMissingAnswers()
    {
        var rules = Rules(AssessmentOutcome.Standard);
        Assert.Null(Service.AssessLife(First with { ProductVersionId = Guid.NewGuid() }, Form, rules).Assessment);
        Assert.Null(Service.AssessLife(First with { QuestionnaireVersionId = Guid.NewGuid() }, Form, rules).Assessment);
        Assert.Null(Service.AssessLife(First with { Life = default }, Form, rules).Assessment);
        Assert.Null(Service.AssessLife(First, Form, Rules(default(AssessmentOutcome))).Assessment);
        Assert.Null(Service.AssessLife(First with { Answers = [] }, Form, rules).Assessment);
    }

    [Fact]
    public void PublishedLegacyOutcomesRetainPriorityAndRuleIdentity()
    {
        var legacy = new RuleVersion(Form.QuestionnaireVersionId, Guid.NewGuid(),
            [new("a", 1, "flag", RuleOperator.Equal, "Yes", SimulationOutcome.Accept, "First"),
             new("b", 2, "flag", RuleOperator.Equal, "Yes", SimulationOutcome.Refer, "Second")]);
        var result = Service.AssessLife(First, Form, AssessmentRules.FromPublished(legacy)).Assessment!;
        Assert.Equal(AssessmentOutcome.Referred, result.Outcome);
        Assert.Equal(legacy.RuleVersionId, result.RuleVersionId);
    }
}
