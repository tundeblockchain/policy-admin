# PAS-15 local database

The baseline provisions the synthetic Sprint 1 identity mapping, archived states, events and field changes in PostgreSQL. It introduces no customer data or policy business rules. See the [database conventions](../docs/architecture/database.md) and [local environment](../docs/engineering/local.md).

## Local setup

Use the project root and the local environment variables from PAS-7. Start PostgreSQL before running migrations. The migration service uses the local bootstrap role. Keep it separate from API credentials.

```sh
docker compose up -d --wait postgres
docker compose run --rm --no-deps migrate update
docker compose run --rm --no-deps migrate update
docker compose exec -T postgres psql -U pas_local -d policy_admin < database/verify.sql
```

The last command uses a POSIX shell. In PowerShell use the following command instead.

```powershell
Get-Content -Raw database/verify.sql | docker compose exec -T postgres psql -U pas_local -d policy_admin
```

Expect three changesets on a fresh cluster with the demo context, then no pending changes. The SQL assertions run in a transaction that rolls back. PostgreSQL sequence gaps are expected. Demo profiles are gated by the explicit demo context in Compose. Never enable it on a hosted installation.

Changeset 003 backfills ChangedBy and DateModified from each row's originating event, including archived rows. Event exposes generated aliases for Actor and ProcessedAt. Pass a nonblank username in the actor parameter. The demo seed uses the service username demo. Adding columns and backfilling takes table locks. Rehearse on a copy before applying to populated databases.

## Service contract

- The application role `pas_api` is a cluster-wide NOLOGIN group. The future service setup must grant membership to a dedicated login, provisioned outside change history. It can execute only the profile fetch in the pas schema. The bootstrap role is never for use by the API.
- Bind the verified Firebase UID as text to `CALL pas."Profile_f"($1, NULL)`. Read the single JSONB output column. An inactive or unmapped UID returns SQL NULL. Map denial in the service. Successful output contains displayName, roles, permissions and brokerageId. The API must never accept a caller-selected UID or scope.
- Integration fixtures exercise `Profile_u` with explicit insert or update intent, and `Profile_d` to archive and remove. The UID is the external key. The revision is the state-producing event ID, an opaque concurrency token. An update or delete locks that UID and checks the expected revision before writing history. Events capture the actor, operation, request and transaction time. Archive rows link the original event to its replacement. A repeated request fails with unique violation. A missing update target fails with no data found. Do not retry either as an insert.
- The sample writes are restricted to the migration owner. Each owns one event per request. A future multi-record business transaction needs a shared event supplied by its service. This identity baseline does not model effective-dated policy history.

## Isolated verification

Run `python database/verify.py` with Python 3.11+, Docker and Compose v2.39+. No local environment file is needed. The runner supplies random test settings, uses a unique Compose project and starts only a temporary PostgreSQL cluster without published ports. It verifies migration replay, role restrictions, atomic rollback, delete replay, a rollback to an empty baseline, reapplication, two simultaneous writes to one revision and a dump restored to a second database. It compares all current, archived, event and audit rows and removes the temporary project on exit.

Run destructive rollback tests only on disposable clusters. The baseline creates a new schema and cluster role and requires both names to be unused. The reverse changesets remove the demo rows, schema and role. A modified event history blocks demo removal. Use a tested restore or forward repair for data-bearing installations. No existing business tables are rewritten or locked by this initial migration.
