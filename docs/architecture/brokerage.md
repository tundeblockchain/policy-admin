# Broker record access

[BrokerScope](../../backend/PolicyAdmin.Service/Policies/BrokerScope.cs) makes the broker-specific decision for one request. The [profile middleware](services.md) supplies the verified subject and current access profile. Read them through `context.GetBrokerScope()` after profile resolution. A missing broker scope cannot authorise a broker action. Internal access needs its own explicit authorisation.

## Record and action checks

Build [`RecordAssignment`](../../backend/PolicyAdmin.Repository/Models/RecordAssignment.cs) from a server-owned brokerage and assigned Firebase subject. Ignore request parameters, identity claims and browser state that attempt to supply scope. Compare identifiers exactly.

1. The record must belong to the caller's brokerage, including when the same subject appears on another brokerage's record.
2. The subject must be assigned to the record unless explicitly granted `brokerage.viewAll`. That grant widens the set of records inside one brokerage only. It grants no actions.
3. Apply the action check below. Multiple roles contribute effective grants. The Broker Read-Only restriction prevents mutation even when grants overlap.

| Call | Required grants and conditions |
| --- | --- |
| CanFetch | `customers.fetch` |
| CanEdit | `customers.edit` and no read-only restriction |
| CanReadMedical | `customers.fetch` and `medical.fetch` |
| CanIssue | `policies.issue`, no read-only restriction, completed underwriting and a decision permitting issue |

## Integration boundary

PAS-24 owns role assignment, profile validation and effective grants. Keep administrative endpoints restricted to authorised internal users. Resolve scope again on the next request after any grant change. Never treat a hidden link as access control.

The customer API now applies the verified brokerage and assignment in PostgreSQL for search and direct reads. Policy issuance and medical records remain future work. [The HTTP tests](../../backend/PolicyAdmin.Api.Tests/Scope/BrokerHttpTests.cs) attach synthetic routes only to an in-memory test server using the real authentication and profile middleware. They verify consistent results on search, direct links and attempted writes. They return identical missing and out-of-scope responses. The test write route only checks authorisation.

For customer workflows, apply the same scope before database pagination, counts, search suggestions or exports. Send verified scope values as bound parameters to [fetch routines](database.md). Recheck the stored assignment for direct reads and writes. Guard changes in the same transaction as the update to prevent stale assignments. Do not retrieve medical fields for a general customer response. Source underwriting state from persisted decisions. These persistence and product checks need integration tests when their modules exist.

In the UI, derive action links from current server permissions and refresh after role changes. Use the customer integration tests to exercise two persisted brokerages and the Playwright journey to check denial for an unassigned record. Keep protected details out of navigation after denial, revocation and sign-out.

## Individual registration

On a local demo database with the customer migrations, sign in as staff and open Customers. Use synthetic details and a manual residential address. Save, find the permanent reference by name and enter a move with a later effective date. The old address ends exclusively on the move date. Same-day corrections and postcode lookup remain open. Both checks are simulated.

Staff need customers.fetch and customers.edit for writes. New registrations have no brokerage assignment. Brokers have read-only access to scoped records in this screen. Verify that opening an unassigned reference as a broker returns the same 404 as a missing record.

## Verification

```sh
dotnet test backend/PolicyAdmin.Api.Tests --filter FullyQualifiedName~Tests.Scope
```

The [policy tests](../../backend/PolicyAdmin.Api.Tests/Scope/BrokerScopeTests.cs) cover overlapping roles, unassigned records, medical data and underwriting outcomes. The HTTP tests use synthetic brokerages and Moq at the profile repository boundary. No production credentials or customer records are required.
