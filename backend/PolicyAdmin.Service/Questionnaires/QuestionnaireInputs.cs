using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Questionnaires;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record QuestionnaireInput(QuestionFieldRow[] Fields);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RulesInput(Guid QuestionnaireVersionId, RuleRow[] Rules);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PreviewInput(Guid QuestionnaireVersionId, QuestionAnswer[] Answers);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SimulationInput(Guid QuestionnaireVersionId, Guid RuleVersionId, string Scenario,
    QuestionAnswer[] Answers);
