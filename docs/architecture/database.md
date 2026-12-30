# Stored procedures and record history

Use PascalCase for table and column names. Preserve the exact suffixes below. Double-quote case-sensitive identifiers in PostgreSQL definitions and calls, including SQL issued through Dapper and Npgsql.

| Object | Contract |
| --- | --- |
| `PersonalDetails` | Current rows |
| `PersonalDetails_A` | Archived copies of rows before update or deletion |
| `PersonalDetails_f` | Fetch current data |
| `PersonalDetails_u` | Insert a new row or archive and update an existing row |
| `PersonalDetails_d` | Archive the current row, then physically delete it |
| `Audit_i` | Shared helper to append audit entries |

Apply the same naming pattern to mutable business tables. A new insert has no previous row to archive. Use one write procedure per table for inserts and updates. The shared audit helper is an exception to that naming pattern. Avoid soft-delete flags and archive or audit triggers.

Every PAS table must expose non-null `ChangedBy` (text) and `DateModified` (timestamptz). The .NET service supplies the authenticated username, never a client-selected name or database login. Automated work uses a named service identity. Use PostgreSQL transaction time, distinct from a business effective date. On update or delete, preserve the original row's metadata in the archive. The replacement event and its field audit identify the user who performed the new operation. Liquibase bookkeeping stays outside this convention.

## Responsibilities

.NET services own all business decisions, including authorisation, eligibility, premium calculations, approvals and effective dates. Services coordinate related calls in one transaction and supply the event and actor context. Keep procedures limited to persistence, integrity, archiving and auditing.

For a policy increase, the service records one `Event` and passes its `EventID` to `PolicyBenefit_u` and `Premium_u`. Each archives the affected previous row and records field changes through `Audit_i`. Link archive and audit entries to the event and source record. Preserve unrelated rows. A failed write, archive or audit must roll back the whole transaction.

Use row history for amendments. Retain submitted application snapshots and issued contractual evidence separately. A policy cancellation changes business state and does not itself request a physical deletion.

## Acceptance examples for future integration tests

1. Insert a new customer detail through `PersonalDetails_u`. Fetch it through `PersonalDetails_f` and verify no prior row was archived.
2. Change the surname through `PersonalDetails_u`. Verify the archive contains the original surname and the audit identifies the changed field and event.
3. Call `PersonalDetails_d`. Verify the current row is absent and both prior states remain in `PersonalDetails_A`.
4. Force the premium update to fail during a policy increase. Verify neither the benefit nor the premium changed and no partial event, archive or audit entries remain.

Before implementation, specify how callers distinguish an insert from an update of a missing row and how historical queries handle backdated corrections.

## Sprint 1 database plan

The first demonstration should prove that the authenticated API can fetch a seeded, fictional user's dashboard context through Dapper and Npgsql. Exercise writes in integration tests against disposable PostgreSQL. Customer and policy features belong to later milestones.

For `GET /api/me`, the API passes the verified Firebase UID to the fetch routine. Map the result to `{ displayName, roles: string[], permissions: string[], brokerageId: string | null }`. Return empty arrays for unmapped permissions or roles. A missing user mapping must yield no context. A null brokerage identifier never grants access by itself.

1. Start PostgreSQL locally and run Liquibase after the database is healthy. Keep migration credentials separate from the API role. Grant the API schema usage and execution of approved routines. Test that direct table writes fail. Restrict routine execution to intended roles and qualify object names inside privileged routines.
2. Create the first versioned changesets for the minimal identity mapping, business event, field audit and matching archive. Enforce a unique authentication identity and stable record keys. Retain the source key in the archive without a foreign key that would block deletion of the current row. Keep event references valid after deletion.
3. Agree the routine signatures with the backend before implementation. Bind parameters explicitly and use quoted identifiers. Use PostgreSQL procedures invoked with `CALL` for writes and a typed output parameter for a single-record fetch. Keep all calls on the same connection and transaction. Routines must never commit independently.
4. Run the tests below on a fresh database. Capture commands and results in the implementation PR. Run Liquibase again and verify zero pending changes. Rehearse rollback to the empty baseline and reapply on disposable data only.

### Proposed write contract

Pass an explicit operation to `_u`. Insert creates a key and initial revision. Update and `_d` require a key and expected revision. Lock the existing row, verify the revision before copying it and reject stale or missing targets. Never turn an unsuccessful update into an insert. Return the key and new revision on success. A revision is a concurrency token for one row, not a policy snapshot.

Use a unique request reference on the business event to prevent a retried command from writing twice. Keep both the event that created a row state and the event that replaced it. Record the actor and processing timestamp once for the transaction. Call `Audit_i` for changed fields with sensitive values omitted or masked. Append-only postings and audit records have no ordinary update or delete path.

### Historical correctness

An archive timestamp alone cannot answer both reporting questions. Distinguish business validity from the period during which the system held that information. For effective-dated data, use inclusive starts and exclusive ends on both axes. Record business dates separately from UTC processing instants. Preserve ordering for operations sharing a timestamp.

The .NET service supplies the corrected effective intervals. Preserve the previously recorded timeline before splitting an affected interval, including any unaffected portion. Keep later scheduled changes intact. Enforce no overlapping business intervals for the same key at a given processing cutoff. Fetch the interval containing the requested business date that was known at the requested cutoff. Apply the same cutoff to related records. A future change remains pending until effective.

For example, a cancellation entered on 10 July with effect from 30 June must leave the policy active in a 30 June report as originally known. Rerunning that business date with the correction included must show cancellation. Use a synthetic fixture to prove both answers before introducing policy administration.

### Verification and recovery

| Check | Expected evidence |
| --- | --- |
| Fetch through the API | Known identity resolves to its own context. An unmapped identity receives no other user's data. |
| Two clients update the same revision | Exactly one succeeds, one receives a conflict and only one prior row is archived. |
| Fail after the archive write | Rollback leaves the original row intact and no partial archive, event or audit. |
| Delete and replay | The archive survives the physical delete. Repeating the same request creates no duplicate history. |
| Upgrade and recovery | A repeat migration is a no-op. After restoring a disposable backup, keys, event links and audit counts match the original fixture. |

For subsequent releases, test upgrades from the previous schema as well as empty installs. Add new columns to current and archive tables together. Measure lock time and review query plans on synthetic data before adding history indexes. Keep existing callers compatible during deployment. Use a forward repair or a tested restore for data-bearing migrations.

## Procedure contracts

Put tables and grants in Schema and procedure definitions in StoredProcedures. Include a description, parameter meanings and an amendments section in each procedure. Keep JSON out of SQL and database results. Only historical migrations and conversion of existing audit records deal with the retired format.

PostgreSQL CALL invokes a procedure. Use named parameters and CommandType.StoredProcedure in the repository so Npgsql generates CALL. Profile_f returns one row of typed output columns. A null display name indicates no active match. Access_f opens two cursors for the repository to fetch within one transaction. Dapper maps users and roles separately.
