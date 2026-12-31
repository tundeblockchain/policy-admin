using System.Globalization;
using PolicyAdmin.Service.Questionnaires;
using Xunit;

namespace PolicyAdmin.Api.Tests.Questionnaires;

public sealed class UnderwritingSimulationTests
{
    private static readonly QuestionnaireService Service = new();
    private static readonly QuestionField Group = new("reports", 1, "Reports", QuestionKind.RepeatableGroup, true, []);
    private static readonly QuestionField Flag = new("flag", 2, "Flag?", QuestionKind.YesNo, true, [], "reports");
    private static readonly QuestionField Amount = new("amount", 3, "Amount", QuestionKind.Currency,
        true, [], "reports", "flag", "Yes");
    private static readonly QuestionnaireVersion Form = new(Guid.NewGuid(), Guid.NewGuid(), [Group, Flag, Amount]);
    private static readonly UnderwritingRule Limit = new("high", 1, "amount", RuleOperator.GreaterThanOrEqual, "50",
        SimulationOutcome.Decline, "Synthetic threshold");

    private static RuleVersion Rules(params UnderwritingRule[] rules) =>
        new(Form.QuestionnaireVersionId, Guid.NewGuid(), rules);

    private static QuestionAnswer[] Answers(string amount) =>
    [
        new("reports", 0, ["2"]), new("flag", 1, ["No"]), new("flag", 2, ["Yes"]),
        new("amount", 1, ["500"]), new("amount", 2, [amount])
    ];

    [Theory]
    [InlineData("49.99", SimulationOutcome.Accept)]
    [InlineData("50", SimulationOutcome.Decline)]
    [InlineData("50.01", SimulationOutcome.Decline)]
    public void OnlyVisibleOccurrencesParticipateAndMatchedRulesRetainConfiguredOrder(string amount,
        SimulationOutcome expected)
    {
        var fallback = new UnderwritingRule("low", 2, "flag", RuleOperator.Equal, "Yes", SimulationOutcome.Accept,
            "Synthetic classification");
        var rules = Rules(fallback, Limit);
        var result = Service.SimulateUnderwriting(Form, rules, "Illustration", Answers(amount));
        Assert.Empty(result.Issues);
        var saved = Assert.IsType<UnderwritingSimulation>(result.Simulation);
        Assert.DoesNotContain(saved.Answers, answer => answer.FieldCode == "amount" && answer.Occurrence == 1);
        Assert.Equal(expected, saved.Outcome);
        Assert.Equal(expected == SimulationOutcome.Decline ? new[] { "high", "low" } : ["low"], saved.MatchedRuleCodes);
        Assert.Equal(Form.ProductVersionId, saved.ProductVersionId);
        Assert.Equal(Form.QuestionnaireVersionId, saved.QuestionnaireVersionId);
        Assert.Equal(rules.RuleVersionId, saved.RuleVersionId);
    }

    [Fact]
    public void ReferralBeatsAcceptAndDeclineBeatsBothRegardlessOfOrder()
    {
        var accept = Limit with { Code = "a", Position = 3, Outcome = SimulationOutcome.Accept };
        var refer = Limit with { Code = "r", Position = 2, Outcome = SimulationOutcome.Refer };
        var decline = Limit with { Position = 4 };
        SimulationOutcome? Evaluate(params UnderwritingRule[] rules) =>
            Service.SimulateUnderwriting(Form, Rules(rules), "Test", Answers("75")).Simulation?.Outcome;

        Assert.Equal(SimulationOutcome.Accept, Evaluate(accept));
        Assert.Equal(SimulationOutcome.Decline, Evaluate(decline));
        Assert.Equal(SimulationOutcome.Refer, Evaluate(refer));
        Assert.Equal(SimulationOutcome.Refer, Evaluate(accept, refer));
        Assert.Equal(SimulationOutcome.Decline, Evaluate(accept, refer, decline));
        Assert.Equal(SimulationOutcome.Refer, Evaluate(Limit with { Operand = "100" }));
        Assert.Equal(SimulationOutcome.Refer, Evaluate());
    }

    [Fact]
    public void RejectsStaleVersionsInvalidOperatorsAndIncompleteGroups()
    {
        var rules = Rules(Limit);
        Assert.NotNull(Service.ValidateRuleVersion(Form, rules with { QuestionnaireVersionId = Guid.NewGuid() }));
        Assert.NotNull(Service.ValidateRuleVersion(Form, Rules(Limit, Limit)));
        Assert.NotNull(Service.ValidateRuleVersion(Form, Rules(Limit with { FieldCode = "flag", Operand = "Yes" })));
        Assert.NotNull(Service.ValidateRuleVersion(Form, Rules(Limit with { Operand = "0.001" })));
        Assert.NotNull(Service.ValidateRuleVersion(Form, Rules(Limit with { Reason = "" })));
        var result = Service.SimulateUnderwriting(Form, rules, "Incomplete", Answers("50")[..^1]);
        Assert.Null(result.Simulation);
        Assert.Equal(new QuestionnaireIssue(QuestionnaireIssueKind.Required, "amount", 2), Assert.Single(result.Issues));
        Assert.Null(Service.SimulateUnderwriting(Form, rules, "Empty", [new("reports", 0, ["0"])]).Simulation);
        Assert.Null(Service.SimulateUnderwriting(Form, rules, "Bad", [.. Answers("50"), new("flag", 3, ["No"])]).Simulation);
    }

    [Fact]
    public void RetainsIndependentSimulationSnapshots()
    {
        string[] mutable = ["50"];
        var answers = Answers("50");
        answers[^1] = answers[^1] with { Values = mutable };
        var first = Service.SimulateUnderwriting(Form, Rules(Limit), "Original", answers).Simulation!;
        mutable[0] = "49";
        var second = Service.SimulateUnderwriting(Form, Rules(Limit), "Revised", answers).Simulation!;
        Assert.Equal("50", first.Answers.Last().Values.Single());
        Assert.Equal(SimulationOutcome.Decline, first.Outcome);
        Assert.Equal(SimulationOutcome.Refer, second.Outcome);
        Assert.NotEqual(first.SimulationId, second.SimulationId);
        Assert.NotEqual(first.RuleVersionId, second.RuleVersionId);
    }

    [Fact]
    public void BoundsGroupExpansionBeforeAllocatingRepeatedFields()
    {
        var form = Form with { Fields = [Group, Flag with { Required = false }] };
        QuestionnairePreview Preview(int count) =>
            Service.PreviewQuestionnaire(form, [new("reports", 0, [count.ToString(CultureInfo.InvariantCulture)])]);

        Assert.Equal(QuestionVisibility.MaxExpandedFields, Preview(QuestionVisibility.MaxExpandedFields - 1).Visible.Count);
        Assert.Equal(QuestionnaireIssueKind.ExpansionLimit, Assert.Single(Preview(QuestionVisibility.MaxExpandedFields).Issues).Kind);
        Assert.Equal(QuestionnaireIssueKind.ExpansionLimit, Assert.Single(Preview(int.MaxValue).Issues).Kind);
    }
}
