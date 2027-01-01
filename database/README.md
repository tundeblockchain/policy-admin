# Local identity, role and customer database

The demo provisions synthetic profiles, roles, archived states, events and field changes in PostgreSQL. Customer storage starts empty. Use fictional people and addresses only. See the [database conventions](../docs/architecture/database.md) and [local environment](../docs/engineering/local.md).

## Local setup

Use the project root and the local environment variables from PAS-7. Start PostgreSQL before running migrations. The migration service uses the local bootstrap role. Keep it separate from API credentials.

```sh
docker compose up -d --wait postgres
docker compose run --rm --no-deps migrate update
docker compose run --rm --no-deps migrate update
docker compose exec -T postgres psql -U pas_local -d policy_admin < database/verify-schema.sql
docker compose exec -T postgres psql -U pas_local -d policy_admin < database/verify.sql
```

The last command uses a POSIX shell. In PowerShell use the following command instead.

```powershell
Get-Content -Raw database/verify-schema.sql | docker compose exec -T postgres psql -U pas_local -d policy_admin
Get-Content -Raw database/verify.sql | docker compose exec -T postgres psql -U pas_local -d policy_admin
```

Expect twenty-three applied changesets through PAS-23/25 on a fresh cluster with the demo context, then no pending changes. The SQL assertions run in a transaction that rolls back. PostgreSQL sequence gaps are expected. Demo profiles are gated by the explicit demo context in Compose. Never enable it on a hosted installation.

## Migration paths

Use `baseline.xml` at the stable Liquibase path `changelog/baseline.xml`. It has two mutually exclusive paths. Liquibase may report a skipped changeset during update due to its preconditions. Check the IDs in databasechangelog to see what was applied.

- **New databases** use `Schema/` for the tables and indexes, `StoredProcedures/` for the routines, and optional `Fixtures/` for the demo. Check the installation's applied count with `SELECT count(*) FROM databasechangelog` because demo changesets depend on context. No legacy SQL runs.
- **Existing Sprint 1 databases** at 003 and **PAS-24 databases** at 006 use the same update command. Existing 003 installations first complete the eligible historical steps 004 through 006. Then 007-native-upgrade runs. That transaction rewrites audit columns and installs the same procedures and grants as a new installation. Before the approval and customer migrations, the demo history has seven entries. A non-demo database already at 005 has five. Keep `legacy.xml` and `History/` immutable to preserve the previous checksums. Use the original demo setting. Do not set the reserved legacy context for normal installs or upgrades.
- Back up the database and stop concurrent writes before upgrading. The audit rewrite takes an exclusive lock and requires free disk space. Deploy the matching .NET callers together with the database. The output signatures are incompatible with the previous API.
- On a disposable upgraded database, `rollback-count --count=1` immediately after 007 restores the previous routines, grants and audit types. For fresh disposable demo databases use the applied count for `rollback-count` only with pristine seed data. For a populated database prefer a tested backup or forward repair.
- Append future changesets after the two paths converge. Preserve the original file contents and paths once applied. Record the date, work item and reason in the Amendments block of each new procedure revision.

Audit values are text. Array fields use PostgreSQL array syntax, flags use true or false, and absent values are SQL NULL. The service supplies an authenticated username for each write. Archived rows retain their original metadata.

## Service contract

- The application role `pas_api` is a cluster-wide NOLOGIN group. Grant membership only to a dedicated service login provisioned outside change history. It can execute Profile_f, Access_f, Role_u and UserRoles_u. The login can read the entire access catalogue and make administrative changes through those routines. Never give end users this login. The bootstrap role is never for use by the API.
- Bind the verified UID as text to `CALL pas."Profile_f"($1, NULL, NULL, NULL, NULL)`. The result has DisplayName, Roles (text array), Permissions (text array) and BrokerageId. All four are null for unmapped or inactive users. Resolve denial in the service.
- Integration fixtures exercise `Profile_u` with explicit insert or update intent, and `Profile_d` to archive and remove. The UID is the external key. The revision is the state-producing event ID, an opaque concurrency token. An update or delete locks that UID and checks the expected revision before writing history. Events capture the actor, operation, request and transaction time. Archive rows link the original event to its replacement. A repeated request fails with unique violation. A missing update target fails with no data found. Do not retry either as an insert.
- Direct Profile_u, Profile_d and Role_d calls are restricted to the migration owner. Each owns one event per request. A future multi-record business transaction needs a shared event supplied by its service. This identity baseline does not model effective-dated policy history.

## PAS-24 role administration

- A unique expression index prevents duplicate usernames ignoring case. Role names are immutable keys, with a second index enforcing case-insensitive uniqueness. The indexes add write cost. Adding columns needs exclusive locks and building the username index blocks profile writes. Rehearse on a copy during a maintenance window.
- Profile_f returns the distinct union of assigned role grants at each call. Retained legacy Profile.Permissions values are ignored. There is no implicit grant. No business permission sets are inferred from legacy profiles. Before a non-demo upgrade, reconcile assignments, provision usernames and validate role definitions in a copy. The API treats missing usernames as unavailable for administration.
- The demo requires explicit demo context. It seeds editable templates, a separate internal system administrator and an additional read-only broker in a different brokerage. Do not enable demo context for a populated non-demo database.
- Read the administrative snapshot through AccessRows_f. It consumes and closes the user and role cursors in PostgreSQL. Use REPEATABLE READ for a consistent read-only snapshot. Resolve the actor from the verified UID and the stored username. The service enforces permissions, brokerage restrictions and the last-active-administrator guard.
- For writes use one READ COMMITTED transaction. Call LockAccess before reading the snapshot, recheck authority and apply a single Role_u or UserRoles_u operation. The lock serialises infrequent access changes. Never accept the actor from a client. The procedures do not grant or deny requests on the basis of business policy.
- Role_u accepts request ID, actor, insert/update intent, name, expected revision and grants. UserRoles_u accepts request ID, actor, UID, expected revision, role names and active flag. Stale writes raise P0001. A missing target raises P0002. The role permissions audit uses a role: prefix for the source key. Assignment changes archive the prior profile including its username.

## PAS-28 customers

After either identity baseline, customers.xml installs customer and address storage and typed procedures.
The demo changeset extends Staff and System Administrator with customer fetch and edit grants while preserving other grants.
Role changes made after the demo upgrade prevent its rollback. Customer storage rollback refuses populated tables.

The service supplies the brokerage and assignment filters to CustomerSearch_f and Customer_f.
Only trusted internal calls may omit both filters. The API enforces both fetch and edit permissions on internal writes.
CustomerNumber_f allocates a permanent sequence number. Gaps after aborted transactions are expected.
Customer_u inserts the individual and CustomerAddress_u writes the first manual address in the same transaction.
Each move splits the selected residential period at its effective date. The previous period ends exclusively at that
date and the successor inherits any scheduled end. CustomerAddress_A preserves the original row and metadata.
The date of a move and the database transaction time are independent.

## Isolated verification

Run `dotnet test tests/PolicyAdmin.AcceptanceTests.csproj --filter FullyQualifiedName~DatabaseTests` from the repository root with .NET 10 and Docker. Testcontainers starts temporary PostgreSQL and Liquibase containers with random credentials. The checks cover repeat migration, role restrictions, atomic rollback, delete replay, rollback to an empty baseline, reapplication, simultaneous writers and a dump restored to a second database. All current, archived, event and audit rows are compared. See the [acceptance suite](../tests/README.md).

Run destructive rollback tests only on disposable clusters. The baseline creates a new schema and cluster role and requires both names to be unused. The reverse changesets remove the demo rows, schema and role. A modified event history blocks demo removal. Use a tested restore or forward repair for data-bearing installations.

## Demo approval queue

The explicit demo context adds the Approval and Approval_A tables, two procedures and grants on the existing Staff and System Administrator templates. The migration archives the original grants and keeps unrelated edits. Repeating update leaves these grants untouched. On a disposable database, rolling back the approval changeset restores the prior grants. The rollback refuses to discard queued history or later changes to the affected roles.

The queue shares the administration transaction lock for permission checks. A decision uses the current request revision, creates one event and archives the pending record in the same transaction. Audit entries link the maker, checker and status change to the event. The queue performs no financial postings.

### Approval decisions

PAS-62 adds one demo changeset after the customer migrations. Stop demo writers before upgrading because both approval tables require exclusive schema locks. Upgrade the API and schema together. The replaced Approval_u signature requires decision_reason, checker_uid and checker_name. Approval_f appends Reason, ChangedBy and DateModified. Existing requests retain their original revision and start with a null reason.

A stale EventID raises P0002 without changing history. Updates archive the complete prior state, preserve the maker and record the actor and previous status. Each decision records a Reason entry even if the reason repeats. Transaction and maker stay fixed during amendments. No new indexes are needed because writes still select by primary key.

On a disposable database, rollback-count --count=1 immediately after this migration restores the previous procedures and grants. It refuses to remove reasons or workflow states the earlier version cannot represent, including those in the archive. Use a forward repair or a tested backup for populated environments.

### Authority limits

The demo authority migration adds AuthorityLimit and AuthorityLimit_A. Each first save records differences from the configured defaults. Later saves archive the previous row. Profile deletion archives the override with the same deletion event. The API serialises changes with access updates and approval decisions. Rollback refuses to discard current or archived overrides. Use a tested restore or forward repair once populated.

### Customer relationships

PAS-31 stores one customer role per opaque context and reference. The fetch routine filters both sides by the same server-supplied scope. The customer index locates the source contexts and the primary key locates all members of each context. Only the fetch procedure is granted to pas_api. The migration seeds no links and refuses rollback when current or archived data exists.

### Customer merge proposals and references

The service validates access, actor independence, exact field selections and current customer revisions under locks. The merge procedures consume these decisions in a single transaction. Only the service entry points are granted to pas_api. Each proposal has its own event and each decision archives the pending version. An approval archives the original customer records and displaced address periods, moves relationships, records field changes, and retains the duplicate reference as an alias. Existing aliases follow the latest survivor. Scoped reads resolve aliases, while comparison and change commands use current references.

No checker permissions are seeded by this migration. An administrator can grant customers.approve to a separate authorised internal reviewer. Rollback refuses to discard proposals, decisions or aliases. Use forward repair or a tested restore for populated installations.

### Typed procedure results

Apply the typed results changeset before starting the matching API. Restart the API after migrating so the Npgsql pool loads the new types. Each Rows_f procedure calls its scoped reader, consumes the cursors in order and returns arrays of typed composite rows in one round trip. Empty cursors produce empty arrays. Results are buffered, so measure memory before expanding unbounded searches. LockAccess, LockAccessShared and LockCustomer keep advisory lock keys inside PostgreSQL. Restore the matching previous API before rolling back the result procedures and types.

### Personal relationships

Apply the personal relationship migration before restarting the API. One row stores both endpoints and a half-open business period. Effective end dates retain the row. Amendments archive the previous state, and the event identifies the replacement. The merge writer archives links and moves their endpoints in the same transaction as alias creation. Application writers take customer locks in ordinal reference order. Rollback refuses to remove populated personal relationship tables. Use forward repair or a tested restore after writes.

### Product and rate publication

Apply the publication changeset after the product and rate migrations. Restart the API to load the new composite type. ProductVersion_f and RateVersion_f retain their signatures and overlay the latest submission's status and exclusive end date. Original drafts, imported rates and creator metadata remain unchanged. Publication_f returns submitted attempts and a separate list of import creators, including unsubmitted imports.

For writes acquire LockAccess before reading the access and version snapshots in a READ COMMITTED transaction. The .NET service decides authority, effective dates and predecessor closures. Publication_u accepts a null revision only for a new request ID. Updates require the current event ID and matching version IDs. The same event records the decision and any related interval changes, so identify a revision by its request ID and event ID together. A stale revision raises SQLSTATE 40001 and requires a fresh read before retrying.

Use [the publication assertions](verify-publication.sql) only on a fresh disposable database. The script rolls back synthetic requests, decisions and audit entries. Migration rollback restores the previous readers only when the publication and archive tables are empty. After decisions have been recorded, use a forward repair or a tested backup restore.

PublicationRates_f pages the immutable import by its existing unique key. The service supplies both version IDs and authorises the caller. A missing comparison key returns a null previous rate. Keep both IDs and filters fixed throughout an export. Unfiltered totals come from RateVersion, while filtered totals require a count per page. Large offsets require scanning earlier keys, so use larger batches for exports than for screen views.

### Questionnaire and underwriting simulations

PAS-35 adds immutable definitions and synthetic simulations. It leaves existing procedure signatures unchanged. Creating foreign keys briefly locks the referenced tables, including ProductVersion and Event, so schedule the migration away from long-running writers.

Call QuestionnaireVersion_u with a product ID and fresh questionnaire version ID. Call RuleVersion_u with that questionnaire ID and a fresh rule version ID. RuleSimulation_u takes the three version IDs, a fresh simulation ID and the .NET evaluation result. Map the typed arrays with Npgsql. Each corresponding fetch returns newest first within a single parent ID. Each write creates a separate event and rejects duplicate identities.

Use only synthetic answers and fictional attachment references. The service controls access, visibility, rule precedence and approval. Each simulation retains its exact definitions, inputs and matched rule codes through immutable links. The audit omits answers and scenario details.

Run [questionnaire assertions](verify-questionnaires.sql) on a disposable database. Rolling back this changeset takes an exclusive lock and refuses to drop any questionnaire history. After writes, retain the migration and apply a forward fix or restore a tested backup.

### Questionnaire publication

Apply the additive migration before restarting the API. Foreign keys briefly lock RuleVersion and Event. QuestionnairePublication_f buffers all attempts and definitions, excluding simulations. Monitor memory as the catalogue grows.

Acquire LockAccess in READ COMMITTED before evaluating a write. QuestionnairePublication_u takes a fresh request ID and null revision for each attempt. Decisions require the matching pair and current event ID. A stale revision raises 40001. Run [publication assertions](verify-questionnaire-publication.sql) on an empty disposable installation. Rollback refuses recorded attempts or archives. Use forward repair or restore a tested backup after writes.

### Premium simulations

PAS-38 adds new routines and tables without replacing the existing API. Creating foreign keys briefly takes share row exclusive locks on the referenced tables. Schedule the migration away from import activity. Restart the API after deploying its composite type mappings.

- FormulaVersion_u appends the settings and all benefit factors under one event. FormulaVersion_f returns the product's versions with their benefit definitions. PolicyFeeGbp maps to the formula's annual policy fee.
- SimulationRate_f accepts canonical rate keys and returns one composite per key in the same order. A missing rate is null. The service supplies the product, formula and rate references and all calculation results.
- SimulationBatch_u saves scenarios, covers, both outcomes and successful breakdowns atomically. The batch pins current and proposed references separately. Failure rows store a reason without a premium. Policy fees come from the immutable formula.
- SimulationBatch_f lists summaries for a product when BatchId is null. Supply both IDs to fetch the retained details. Join the input and output arrays by ScenarioId, IsProposed and BenefitCode where applicable.

The service must verify permissions before exposing any history. Use verified usernames for ChangedBy and unique identifiers for each append. Keep calculation and rounding in the service. Existing drafts, rates and published versions remain unchanged.

Run the [schema](verify-schema.sql) and [simulation](verify-simulation.sql) checks on a disposable database through DatabaseTests. Roll back only an empty migration. After the first saved formula, retain the tables and use a forward repair or restore a tested backup.

See [formula approval and quotation storage](../docs/architecture/quotation-storage.md) for PAS-64 and PAS-22, [quote history](quote-history.md) for PAS-23 and PAS-25 and [application drafts](application-draft.md) for PAS-29.
