using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Questionnaires;
using Xunit;

namespace PolicyAdmin.Api.Tests.Questionnaires;

public sealed class CatalogTests
{
    private static readonly Guid Product = Guid.NewGuid(), Form = Guid.NewGuid(), Rule = Guid.NewGuid();
    private static readonly AccessActor Manager = new("uid", new("Tester", ["Staff"], ["products.manage"], null));
    private static readonly QuestionFieldRow Field = new("flag", 1, "Flag?", "YesNo", true, [], null, null, null);
    private static readonly RuleRow Condition = new("r", 1, "flag", "Equal", "Yes", "Decline", "Synthetic");
    private readonly Mock<IQuestionnaireRepository> repository = new(MockBehavior.Strict);
    private readonly QuestionnaireCatalogService service;
    private QuestionnaireWrite? saved;

    public CatalogTests()
    {
        service = new(repository.Object, new QuestionnaireService());
    }

    private void Setup(bool granted = true)
    {
        var state = new AccessSnapshot([new("uid", "verified", "Test", ["Staff"], null, true, 1)],
            [new("Staff", granted ? ["products.manage"] : [], 1)]);
        QuestionnaireCatalog catalog = new([new(Product, Form, [Field], "tester", DateTime.UnixEpoch)],
            [new(Form, Rule, [Condition], "tester", DateTime.UnixEpoch)], []);
        repository.Setup(r => r.FetchOrAppendAsync(Product, It.IsAny<Func<AccessSnapshot, string?>>(),
                It.IsAny<Func<QuestionnaireCatalog, AccessResult<QuestionnaireWrite>>?>(), default))
            .ReturnsAsync((Guid _, Func<AccessSnapshot, string?> authorize,
                Func<QuestionnaireCatalog, AccessResult<QuestionnaireWrite>>? prepare, CancellationToken _) =>
            {
                var user = authorize(state);
                if (user is null)
                    return new AccessResult<QuestionnaireCatalog>(AccessOutcome.Forbidden);

                Assert.Equal("verified", user);
                var decision = prepare?.Invoke(catalog);
                saved = decision?.Data;
                return new AccessResult<QuestionnaireCatalog>(decision?.Outcome ?? AccessOutcome.Allowed, catalog);
            });
    }

    [Fact]
    public async Task RejectsBrokersAndUnauthorisedStaffWithoutAccessingStorage()
    {
        AccessActor broker = new("uid", new("Test", ["Broker"], ["products.manage"], "brokerage"));
        AccessActor denied = new("uid", new("Test", ["Staff"], [], null));
        foreach (var actor in new[] { broker, denied })
            Assert.Equal(AccessOutcome.Forbidden, (await service.FetchCatalogAsync(actor, Product, default)).Outcome);
    }

    [Fact]
    public async Task RejectsRevokedGrantsInsideTransaction()
    {
        Setup(false);
        var result = await service.CreateQuestionnaireAsync(Manager, Product, new([Field]), default);
        Assert.Equal(AccessOutcome.Forbidden, result.Outcome);
        Assert.Null(saved);
    }

    [Fact]
    public async Task CreatesNewVersionIdentifiersAndPreviewsWithoutPersisting()
    {
        Setup();
        await service.CreateQuestionnaireAsync(Manager, Product, new([Field]), default);
        Assert.NotEqual(Guid.Empty, Assert.IsType<SaveQuestionnaire>(saved).QuestionnaireVersionId);
        await service.CreateRulesAsync(Manager, Product, new(Form, [Condition]), default);
        Assert.NotEqual(Guid.Empty, Assert.IsType<SaveRules>(saved).RuleVersionId);
        var result = await service.PreviewQuestionnaireAsync(Manager, Product, new(Form, []), default);
        Assert.Equal(QuestionnaireIssueKind.Required, Assert.Single(result.Data!.Issues).Kind);
        Assert.Null(saved);
    }

    [Fact]
    public async Task ValidatesVersionLinksAndComputesOutcomeServerSide()
    {
        Setup();
        var input = new SimulationInput(Form, Rule, "Illustration", [new("flag", 0, ["Yes"])]);
        await service.SimulateUnderwritingAsync(Manager, Product, input, default);
        var simulation = Assert.IsType<SaveSimulation>(saved);
        Assert.Equal("Decline", simulation.Outcome);
        Assert.Equal("r", Assert.Single(simulation.MatchedRuleCodes));
        var missing = input with { RuleVersionId = Guid.NewGuid() };
        var result = await service.SimulateUnderwritingAsync(Manager, Product, missing, default);
        Assert.Equal(AccessOutcome.Missing, result.Outcome);
        Assert.Null(saved);
    }

    [Fact]
    public async Task RejectsNonCanonicalEnumsAndMissingAnswers()
    {
        Setup();
        var form = await service.CreateQuestionnaireAsync(Manager, Product, new([Field with { Kind = "0" }]), default);
        var rules = await service.CreateRulesAsync(Manager, Product, new(Form, [Condition with { Outcome = "0" }]), default);
        var simulation = await service.SimulateUnderwritingAsync(Manager, Product, new(Form, Rule, "Empty", []), default);
        Assert.Equal(AccessOutcome.Invalid, form.Outcome);
        Assert.Equal(AccessOutcome.Invalid, rules.Outcome);
        Assert.Equal(AccessOutcome.Invalid, simulation.Outcome);
        Assert.Null(saved);
    }
}
