namespace PolicyAdmin.Repository.Models;

// Stable values shared with QuoteHistory.sql. Retire codes in place to preserve historical records.
public enum QuoteRelation
{
    Root = 1,
    Revision = 2,
    Duplicate = 3,
    Reprice = 4
}

// Only Accepted and Converted are recorded actions. The remaining statuses are derived on read.
public enum QuoteStatus
{
    Calculated = 1,
    Accepted = 2,
    Converted = 3,
    Expired = 4,
    Superseded = 5
}
