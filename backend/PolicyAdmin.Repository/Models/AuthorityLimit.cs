namespace PolicyAdmin.Repository.Models;

public sealed record AuthorityLimit(string Uid, decimal Underwriting, decimal Claims, long Revision);
public sealed record LimitDecision(AccessOutcome Outcome, string? Actor = null,
    decimal? PreviousUnderwriting = null, decimal? PreviousClaims = null);
