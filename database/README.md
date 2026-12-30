# Local identity and role database

The demo provisions synthetic profiles, roles, archived states, events and field changes in PostgreSQL. It introduces no customer data or policy business rules. See the [database conventions](../docs/architecture/database.md) and [local environment](../docs/engineering/local.md).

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

Expect six changesets on a fresh cluster with the demo context, then no pending changes. The SQL assertions run in a transaction that rolls back. PostgreSQL sequence gaps are expected. Demo profiles are gated by the explicit demo context in Compose. Never enable it on a hosted installation.

Changeset 003 backfills ChangedBy and DateModified from each row's originating event, including archived rows. Event exposes generated aliases for Actor and ProcessedAt. Pass a nonblank username in the actor parameter. The demo seed uses the service username demo. Adding columns and backfilling takes table locks. Rehearse on a copy before applying to populated databases.

## Service contract

- The application role `pas_api` is a cluster-wide NOLOGIN group. Grant membership only to a dedicated service login provisioned outside change history. It can execute Profile_f, Access_f, Role_u and UserRoles_u. The login can read the entire access catalogue and make administrative changes through those routines. Never give end users this login. The bootstrap role is never for use by the API.
- Bind the verified Firebase UID as text to `CALL pas."Profile_f"($1, NULL)`. Read the single JSONB output column. An inactive or unmapped UID returns SQL NULL. Map denial in the service. Successful output contains displayName, roles, permissions and brokerageId. The API must never accept a caller-selected UID or scope.
- Integration fixtures exercise `Profile_u` with explicit insert or update intent, and `Profile_d` to archive and remove. The UID is the external key. The revision is the state-producing event ID, an opaque concurrency token. An update or delete locks that UID and checks the expected revision before writing history. Events capture the actor, operation, request and transaction time. Archive rows link the original event to its replacement. A repeated request fails with unique violation. A missing update target fails with no data found. Do not retry either as an insert.
- Direct Profile_u, Profile_d and Role_d calls are restricted to the migration owner. Each owns one event per request. A future multi-record business transaction needs a shared event supplied by its service. This identity baseline does not model effective-dated policy history.

## PAS-24 role administration

- Changeset 004 adds nullable usernames to current and archived profiles and creates Role and Role_A. A unique expression index prevents duplicate usernames ignoring case. Role names are immutable keys, with a second index enforcing case-insensitive uniqueness. The indexes add write cost. Adding columns needs exclusive locks and building the username index blocks profile writes. Rehearse on a copy during a maintenance window.
- Changeset 005 returns the distinct union of assigned role grants at each Profile_f call. Retained legacy Profile.Permissions values are ignored. There is no implicit grant. No business permission sets are inferred from legacy profiles. Before a non-demo upgrade, reconcile assignments, provision usernames and validate role definitions in a copy. The API treats missing usernames as unavailable for administration.
- Changeset 006 requires explicit demo context and original unmodified fixture history. It seeds editable templates, a separate internal system administrator and an additional read-only broker in a different brokerage. Do not enable demo context for a populated non-demo database.
- Read the administrative snapshot using CALL pas."Access_f"(NULL). Its JSONB result contains users and roles with revision tokens. Resolve the actor from the verified UID and the stored username. The service enforces permissions, brokerage restrictions and the last-active-administrator guard.
- For writes use one READ COMMITTED transaction. Acquire pg_advisory_xact_lock(24) before reading the snapshot, recheck authority and apply a single Role_u or UserRoles_u operation. The lock serialises infrequent access changes. Never accept the actor from a client. The procedures do not grant or deny requests on the basis of business policy.
- Role_u accepts request ID, actor, insert/update intent, name, expected revision and grants. UserRoles_u accepts request ID, actor, UID, expected revision, role names and active flag. Stale writes raise P0001. A missing target raises P0002. The role permissions audit uses a role: prefix for the source key. Assignment changes archive the prior profile including its username.
- Reversing the last three demo changesets on untouched disposable data restores the Sprint 1 routines. For real changes, repair forward or restore a verified backup. Rolling back to an earlier contract could reactivate legacy grants.

## Isolated verification

Run `dotnet test tests/PolicyAdmin.AcceptanceTests.csproj --filter FullyQualifiedName~DatabaseTests` from the repository root with .NET 10 and Docker. Testcontainers starts temporary PostgreSQL and Liquibase containers with random credentials. The checks cover repeat migration, role restrictions, atomic rollback, delete replay, rollback to an empty baseline, reapplication, simultaneous writers and a dump restored to a second database. All current, archived, event and audit rows are compared. See the [acceptance suite](../tests/README.md).

Run destructive rollback tests only on disposable clusters. The baseline creates a new schema and cluster role and requires both names to be unused. The reverse changesets remove the demo rows, schema and role. A modified event history blocks demo removal. Use a tested restore or forward repair for data-bearing installations.
