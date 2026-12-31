using PolicyAdmin.Service.Questionnaires;
using Xunit;

namespace PolicyAdmin.Api.Tests.Questionnaires;

public sealed class QuestionnaireTests
{
    private static readonly QuestionnaireService Service = new();
    private static readonly QuestionField Opening = new("use", 1, "Fictional use?", QuestionKind.YesNo, true, []);
    private static readonly QuestionField FollowUp = new("howOften", 2, "How often?", QuestionKind.Number, true, [],
        VisibleWhenCode: "use", VisibleWhenValue: "Yes");
    private static readonly QuestionnaireVersion Form = new(Guid.NewGuid(), Guid.NewGuid(), [FollowUp, Opening]);

    [Fact]
    public void RejectsBrowserBlankTextAndOversizedUtf8Codes()
    {
        const string blank = " \uFEFF ";
        Assert.False(QuestionValues.IsText(blank));
        Assert.NotNull(Service.ValidateQuestionnaire(Form with { Fields = [Opening with { Label = blank }] }));
        var limit = new string('a', QuestionValues.MaximumCodeBytes);
        Assert.True(QuestionValues.IsCode(limit));
        Assert.False(QuestionValues.IsCode(limit[..^1] + "é"));
    }

    [Fact]
    public void YesRevealsRequiredFieldInConfiguredOrder()
    {
        var result = Service.PreviewQuestionnaire(Form, [new("use", 0, ["Yes"])]);
        Assert.Equal(["use", "howOften"], result.Visible.Select(item => item.FieldCode));
        Assert.Equal(new QuestionnaireIssue(QuestionnaireIssueKind.Required, "howOften", 0), Assert.Single(result.Issues));
    }

    [Fact]
    public void HidingAQuestionRemovesStaleValuesAndNestedDependencies()
    {
        var chained = new QuestionField("details", 3, "Detail", QuestionKind.Text, true, [],
            VisibleWhenCode: "howOften", VisibleWhenValue: "4");
        var form = Form with { Fields = [Opening, FollowUp, chained] };
        var result = Service.PreviewQuestionnaire(form, [new("use", 0, ["No"]), new("howOften", 0, ["4"])]);
        Assert.Empty(result.Issues);
        Assert.Equal("use", Assert.Single(result.Visible).FieldCode);
        Assert.Equal("use", Assert.Single(result.Answers).FieldCode);
    }

    [Fact]
    public void RejectsDuplicatesUnknownFieldsBadOptionsAndUnresolvableDependencies()
    {
        QuestionField[] invalid =
        [
            FollowUp with { Position = Opening.Position }, FollowUp with { Code = Opening.Code },
            FollowUp with { VisibleWhenCode = "unknown" }, FollowUp with { ParentCode = Opening.Code },
            FollowUp with { VisibleWhenValue = "Sometimes" }, FollowUp with { VisibleWhenCode = null },
            FollowUp with { Position = 0 }, FollowUp with { VisibleWhenCode = FollowUp.Code },
            FollowUp with { Kind = QuestionKind.SingleChoice, Options = ["A", "A"] },
            FollowUp with { Kind = QuestionKind.RepeatableGroup }
        ];
        foreach (var field in invalid)
            Assert.NotNull(Service.ValidateQuestionnaire(Form with { Fields = [Opening, field] }));

        var entry = new QuestionAnswer("use", 0, ["Yes"]);
        Assert.NotEmpty(Service.PreviewQuestionnaire(Form, [entry, entry]).Issues);
        Assert.NotEmpty(Service.PreviewQuestionnaire(Form, [new("unknown", 0, ["Yes"])]).Issues);
        Assert.NotEmpty(Service.PreviewQuestionnaire(Form, [entry with { Occurrence = 1 }]).Issues);
    }

    [Theory]
    [InlineData(QuestionKind.Number, "0.00000000000000000000000000001", false)]
    [InlineData(QuestionKind.Number, "-2.5000", true)]
    [InlineData(QuestionKind.Currency, "1.001", false)]
    [InlineData(QuestionKind.Currency, "1.01", true)]
    [InlineData(QuestionKind.Date, "2028-02-29", true)]
    [InlineData(QuestionKind.Date, "2027-02-29", false)]
    [InlineData(QuestionKind.Text, "  ", false)]
    [InlineData(QuestionKind.Text, "Synthetic", true)]
    [InlineData(QuestionKind.YesNo, "yes", false)]
    [InlineData(QuestionKind.Attachment, "evidence.pdf", false)]
    [InlineData(QuestionKind.Attachment, "00000000-0000-0000-0000-000000000000", false)]
    [InlineData(QuestionKind.Attachment, "b97a8cb1-c75f-4f76-9ddb-6ac225163106", true)]
    public void ValidatesTypedAnswers(QuestionKind kind, string value, bool valid)
    {
        var form = Form with { Fields = [Opening with { Kind = kind }] };
        var result = Service.PreviewQuestionnaire(form, [new("use", 0, [value])]);
        Assert.Equal(valid, result.Issues.Count == 0);
    }

    [Theory]
    [InlineData(QuestionKind.MultipleChoice, "A", "B", true)]
    [InlineData(QuestionKind.MultipleChoice, "A", "A", false)]
    [InlineData(QuestionKind.MultipleChoice, "A", "Unknown", false)]
    [InlineData(QuestionKind.SingleChoice, "A", "B", false)]
    public void EnforcesChoiceOptionsAndCardinality(QuestionKind kind, string first, string second, bool valid)
    {
        var choice = Opening with { Kind = kind, Options = ["A", "B"] };
        var form = Form with { Fields = [choice, FollowUp with { VisibleWhenValue = "B", Required = false }] };
        var result = Service.PreviewQuestionnaire(form, [new("use", 0, [first, second])]);
        Assert.Equal(valid, result.Issues.Count == 0);
        Assert.Equal(valid, result.Visible.Any(field => field.FieldCode == "howOften"));
    }
}
