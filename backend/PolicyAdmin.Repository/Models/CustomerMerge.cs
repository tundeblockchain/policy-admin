namespace PolicyAdmin.Repository.Models;

public sealed record MergeProposal(string Survivor, string Duplicate, string SurvivorRevision,
    string DuplicateRevision, Dictionary<string, string> Choices);

public sealed record MergeDecision(string Revision, string? Reason);

public sealed record MergeComparison(CustomerRecord Survivor, CustomerRecord Duplicate,
    string SurvivorRevision, string DuplicateRevision, string[] Fields);

public sealed record MergeReview(string Id, string Revision, string MakerName, bool CanDecide,
    Dictionary<string, string> Choices, MergeComparison? Comparison);

public sealed record MergeCustomer(string Reference, long Revision, string? BrokerageId, string? AssignedSubject);

public sealed record MergeRow(long Id, string Survivor, string Duplicate, long SurvivorRevision,
    long DuplicateRevision, string[] SelectedFields, string[] DuplicateFields,
    string Maker, string MakerName, long Revision, string Status)
{
    // Npgsql exposes text[] as System.Array in metadata. Map by named properties.
    private MergeRow() : this(default, null!, null!, default, default, [], [], null!, null!, default, null!) { }
}

public sealed record MergeState(AccessSnapshot Access, MergeRow[] Proposals,
    Dictionary<string, MergeCustomer> Customers, Dictionary<string, CustomerRecord> Records)
{
    public Dictionary<string, PersonalRelationshipRow[]> PersonalLinks { get; init; } = [];
}

public sealed record MergeCommand(string Subject, string Actor, MergeRow Row, string? Decision, string? Reason);
