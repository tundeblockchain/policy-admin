namespace PolicyAdmin.Repository.Models;

// Loaded from persistence, never bound from a route, request body or query string.
public sealed record RecordAssignment(string BrokerageId, string? AssignedSubject);
