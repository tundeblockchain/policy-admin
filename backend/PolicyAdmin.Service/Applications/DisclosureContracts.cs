using System.Text.Json.Serialization;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Questionnaires;

namespace PolicyAdmin.Service.Applications;

public enum DisclosureOperation { Fetch = 1, Preview = 2, Save = 3, Submit = 4 }

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DisclosureRequest(int? Revision = null, int? Life = null, QuestionAnswer[]? Answers = null,
    bool Declared = false, bool Consented = false);

public sealed record DisclosureSummary(int Revision, bool CanViewAnswers, bool CanSubmit,
    QuestionFieldRow[] Fields, LifeDisclosure[] Lives, DisclosureSubmission[] Submissions, bool ReadOnly = false);

public sealed record LifeDisclosure(int Life, IReadOnlyList<QuestionAnswer> Answers,
    IReadOnlyList<VisibleQuestion> Visible, IReadOnlyList<QuestionnaireIssue> Issues,
    bool Declared, bool Consented, bool Saved);

public sealed record DisclosureSubmission(int Number, DateTimeOffset SubmittedAt, DisclosureAssessment[] Assessments);

public sealed record DisclosureAssessment(int Life, string Outcome, bool ManualReview);
