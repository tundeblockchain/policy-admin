# PAS-64 formula publication contract

On 30 June a new quote uses the existing published formula. On 1 July it uses the approved successor starting that day. An unchanged valid quote retains its original product, rate and formula identifiers. If a new quote lacks a unique published match for any of the three, PAS-22 must stop before pricing.

## Additive migration

Append a dedicated Liquibase include after `questionnaire-publication.xml` in `database/baseline.xml`. Leave applied files, existing procedure signatures and simulator rows intact. An existing formula without a publication remains available for simulation.

- In `Schema/`, create `pas."FormulaPublication"` keyed by attempt `Id uuid`. Reference immutable `FormulaVersionId uuid` and derive the product and author from `FormulaVersion`. A formula attempt must never look like a product approval in `Publication`, where a null rate denotes a product.
- Store `EffectiveFrom date` and nullable `EffectiveTo date` on the attempt. Enforce a nonempty interval with inclusive start and exclusive end. Keep submitted dates immutable except for service-directed closure of an open end.
- Mirror `Publication` for status, maker, checker, reason, submitted and latest event keys, non-null username `ChangedBy` and transaction timestamp `DateModified`. Index attempts by formula and descending submitted event. Copy prior states into `FormulaPublication_A` keyed by `(Id, EventID)` with replacement event `ReplacedBy`. Retain rejected and withdrawn attempts.

## Typed procedures

Use quoted PascalCase names in `StoredProcedures/`, documented directions, meanings and dated amendments. Use schema-qualified objects, `SECURITY DEFINER`, fixed `pg_catalog` search path and execution grants to `pas_api` only among application roles. Revoke public execution and deny direct table access.

- `FormulaPublication_f(IN ProductVersionId uuid, OUT Rows pas.formula_publication_result[])` scopes attempts by product. Null requests the full internal queue. Order by submitted event descending, then ID. Return an empty array on no match.
- Each result contains `Id, ProductVersionId, FormulaVersionId` (uuid), `EffectiveFrom, EffectiveTo` (date), `Status, MakerUid, Maker, Checker, Reason, CreatedBy, ChangedBy` (text), `Revision` (latest event bigint) and `DateModified` (timestamptz). Reuse `FormulaVersion_f` for immutable settings and benefit rows.
- `FormulaPublication_u` takes named inputs `Id, FormulaVersionId` (uuid), `EffectiveFrom, EffectiveTo` (date), `Status, ActorUid, ActorName, Reason, CheckerUid, Checker` (text), `Revision` (bigint) and nullable `ProductClosureId, FormulaSuccessorId` (uuid). Return `OUT EventID bigint`. Null revision inserts a new attempt. Otherwise lock and match ID, formula and revision before archiving. Reject stale or missing rows with SQLSTATE `40001`.
- With both optional IDs null, create an event. For predecessor closure, set exactly one ID to the old product publication closed by `Publication_u` or the successor formula attempt just approved in this transaction. Reuse its event after checking the locked source, actor, product and boundary date. Preserve the original decision metadata when closing an interval. Call `Audit_i` for changed fields. Never commit inside a procedure.

## Service integration and recovery

For decisions, acquire `LockAccess` first in a read-committed transaction, then refetch grants and timelines. The .NET service checks independence, permissions and product coverage. It may close one earlier open-ended formula for the same product at the successor start. Reject ambiguous, bounded or future overlaps. Extend product replacement to close an affected open formula alongside the old product and rates in that transaction. A rate-only change leaves the formula untouched. For pricing, take the shared access lock before reading the three timelines in one transaction. This prevents publication and role changes mid-calculation.

Before enabling publication, upgrade every product writer to coordinate closures. Test competing approvals, stale revisions, revoked grants, audit failure after closure, the July boundary and preserved snapshots. Inspect query plans and measure foreign-key lock time on synthetic data. Verify fresh install, upgrade, repeat migration, unchanged simulator access and execution grants. Rehearse empty rollback and reapply. Refuse rollback with current or archived attempts and compare event, audit and decision keys after a disposable backup restore.

**Approval policy** — Capture dates at submission and use RateChange authority. Require at least one successful saved simulation result for the exact formula version. FormulaEvidence_f returns both the eligible version IDs and the immutable formula definitions. Failed scenarios never count as evidence.
