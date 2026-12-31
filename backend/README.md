# Application health and profile access

The ASP.NET Core API targets .NET 10. Run the following from the repository root with a compatible SDK, .NET 10 runtime and NuGet access.

```sh
dotnet build backend/PolicyAdmin.slnx -warnaserror
dotnet test backend/PolicyAdmin.slnx --no-build
dotnet test tests/PolicyAdmin.AcceptanceTests.csproj --filter FullyQualifiedName~ReadinessTests
```

The last command requires Docker with Linux containers. Testcontainers starts PostgreSQL and Liquibase on an isolated network with temporary credentials. The test checks missing migrations, missing grants, readiness after granting access, database outage and recovery without restarting the API. See the [full acceptance suite](../tests/README.md).

## Project boundaries

- `PolicyAdmin.Api` hosts ASP.NET Core controllers, Firebase validation and HTTP response mapping.
- `PolicyAdmin.Service` implements service interfaces and business policies. It rechecks sensitive changes against the snapshot locked by the repository.
- `PolicyAdmin.Repository` contains database setup, typed models, repository interfaces and Dapper implementations. It owns connection and transaction lifetimes.

## Local startup

The API loads `PolicyAdmin.Api/appsettings.json` automatically. Its `ConnectionStrings:PolicyAdmin` value is intentionally empty. Override it with `ConnectionStrings__PolicyAdmin` at runtime. Without a configured database, liveness returns 200 and readiness returns 503. Keep only configuration names in `ConnectionStringNames.cs`.

Start the [local environment](../docs/engineering/local.md) and apply the [database migrations](../database/README.md). Provision a dedicated login once in the local database. Open an interactive shell using `docker compose exec postgres psql -U pas_local -d policy_admin` and run the following. Choose a unique local password at the prompt.

```sql
CREATE ROLE pas_local_api LOGIN IN ROLE pas_api;
\password pas_local_api
\q
```

Supply the connection string to the API process via `ConnectionStrings__PolicyAdmin` using local secret storage. Its format is `Host=127.0.0.1;Port=5432;Database=policy_admin;Username=pas_local_api;Password=<local-secret>`. Never commit credentials or use the bootstrap account for API requests.

For the [local sign-in demo](../frontend/README.md), set `ASPNETCORE_ENVIRONMENT=Development` and `FIREBASE_AUTH_EMULATOR_HOST=127.0.0.1:9099` in the API process only. Keep the listener on loopback. The emulator accepts unsigned demo tokens. Never forward traffic to it from a public interface.

```sh
dotnet run --project backend/PolicyAdmin.Api --no-launch-profile -- --urls http://127.0.0.1:5080
```

- `GET /health/live` returns 200 while the process responds, even when PostgreSQL is offline.
- `GET /health/ready` uses a three-second cancellation budget and a parameterised call to the baseline Profile_f procedure. A null identifier cannot match a profile. The check requires the procedure and execute grant without depending on demo data. It returns 200 on success and 503 with a generic problem and trace ID on outage. It does not validate unrelated changesets.
- `GET /api/me` returns the active database profile for the verified bearer subject. Missing or invalid credentials return 401, denied access returns 403 and an unavailable database returns 503.
- `GET /openapi/v1.json` requires an authorised profile in Development.

Outside the demo, omit the emulator variable and configure `Firebase__ProjectId` for signed tokens. Without a project, protected requests fail closed. The default client uses a same-origin proxy. Set indexed `Frontend__Origins__0` entries only for explicitly trusted cross-origin clients.

For a failed check, verify the database, API login, migrations and grant locally. Restore connectivity and retry readiness without restarting the API. Stop the API with Ctrl+C. No migrations are run by the API.

## Internal role administration

Use verified bearer identities with the [API setup](../docs/architecture/services.md). The demo administrator is `admin@example.test`. Outside the disposable demo, provisioning the first active administrator with a username is an operator decision. No HTTP endpoint creates a Firebase identity.

| Method and path | Grant | Payload or response |
| --- | --- | --- |
| GET /api/admin/users | users.fetch | Array of mapped profiles with identity, username, display name, roles, scope, active status and revision |
| GET /api/admin/roles | roles.fetch | Roles with revisions, and a catalog of selectable permissions |
| POST /api/admin/roles | roles.edit | Name and permissions |
| PUT /api/admin/roles | roles.edit | Immutable name, replacement permissions and current revision |
| PUT /api/admin/users | users.edit | UID, replacement roles, active flag and current revision |

Only internal identities are eligible. The API rechecks write grants after taking the transaction lock and records the mapped username. Successful mutations return 204. Reload the profile and directory. Stale revisions, duplicate names and loss of the last active administrator return 409. Invalid assignments return 400. Unauthorised identities cannot edit by direct request. Restore service after a 503 and reload before retrying an uncertain write.

An administrator must retain grant and role management access. Delegated editors cannot alter administrative assignments or templates. A custom role has internal scope for the demonstration. Assignment of custom roles to external users needs an explicit scope model before rollout. Existing broker templates stay brokerage-bound. A read-only broker cannot gain write access through an overlapping role. Permission labels do not override domain authority limits or independent approval checks.

## Synthetic approval queue

Start the API with the local Firebase emulator and migrate with the demo context. The queue is limited to the configured synthetic people. Under DemoApprovals in appsettings.json, People contains separate illustrative underwriting and claims authority in pounds per identity, while RequiresApproval selects the transactions routed to an independent checker. The code always requires an independent human for ClaimPayment. Missing configuration fails closed. These amounts are defaults until a user has saved limits.

In Users, a System Administrator with user read and edit permissions can open Authority limits for another active internal demo participant. Saving both GBP amounts records the actor and previous values. Zero blocks positive amounts in that category. Refresh the queue to see updated actions. Decisions check the current limits again. This does not change permissions, the global request maximum or the independent checker requirement.

### Maximum request amount

Set `DemoApprovals:MaximumAmount` in the API settings or override it with `DemoApprovals__MaximumAmount` and restart the API. The demo uses one inclusive GBP ceiling of £999,999,999.99 for all transactions with an amount. The configured maximum must be positive, representable in pennies and safe to round-trip through the browser. Invalid values prevent demo startup.

The authenticated queue response carries the ceiling in the `Approval-Maximum-GBP` header, preserving the existing array body. Refresh the queue after changing the setting. The API rejects excessive submissions with HTTP 400. Reducing the ceiling leaves history visible and blocks approval of any pending request above it with HTTP 409. Each checker must still have sufficient authority. Amount-free requests are unaffected.

### Try the queue

1. Sign in as admin@example.test and submit a synthetic request through POST /api/approvals. Supply transaction, description and amount. The amount represents an already assessed exposure. No aggregation of benefits or lives is assumed.
2. Sign in as staff@example.test and fetch GET /api/approvals. The demo checker can review an underwriting decision at £500,000 or a claim payment at £100,000. Higher values stay pending for a checker with sufficient authority. A direct attempt above the limit returns HTTP 409.
3. POST to the desired action below with the current numeric revision from GET /api/approvals. For example, send `{"revision":42,"reason":"Evidence missing"}` to `/api/approvals/{id}/reject`. Only the first valid change to that revision succeeds. Fetch the queue again after any conflict.

| Action under /api/approvals/{id} | Who can act | Result |
| --- | --- | --- |
| approve | Independent authorised checker on a pending request | Approved |
| reject | Same checker rules, with mandatory nonblank reason | Rejected |
| refer | Same checker rules | Referred to original maker |
| withdraw | Original maker with current submission access on a pending request | Withdrawn |
| resubmit | Original maker with current submission access on a referred request | Pending with a fresh revision, replacement description and applicable amount |

All actions require a positive revision. Include a reason of up to 500 characters on any action. Only rejection requires it. Only resubmission accepts description and amount changes. The transaction type and original maker remain fixed. Check the available actions on the returned row and use changedBy and dateModified for the last update. These operations record decisions without executing any payment.

The PAS-62 migration, API and UI must be updated together. Older bodyless approval calls no longer work. Stop writes before updating and keep a tested backup for recovery.

Use fictional information throughout. Production routing, applicant exposure calculations and domain transactions remain separate work.

### Customer relationships

`GET /api/customers/{reference}/relationships` requires customers.fetch. It returns 404 for a missing or inaccessible source. A visible source with no visible related customers returns an empty array. Each shared context contributes one entry per visible related customer with reference, displayName and roles. The same customer may appear in more than one context. The source, context keys, private records and unrelated details are omitted. Context labels, relationship editing and policy linkage await the relevant workflows.

## Customer matching and manual merges

Before registration, POST /api/customers/matches with givenNames, surname, dateOfBirth, postcode and effectiveFrom. Both dates use ISO calendar dates. The response is an array of customer summaries within the current search scope. No visible match returns an empty list. A failed check leaves the form intact. The user may open an existing customer or explicitly create a separate customer.

CustomerMatching in appsettings enables Name, DateOfBirth and Postcode by default. All enabled criteria must match. At least one must be enabled. Name ignores case and repeated whitespace. The residential postcode uses the supplied effective date and ignores whitespace and case. Suggestions are advisory. Registration and matching are separate calls.

Internal System Administrators with customers.fetch and customers.edit can compare two exact references using GET /api/customers/merges/compare with survivor and duplicate query parameters. Send those references, both returned revision strings and a choices object to POST /api/customers/merges. Each differing field requires either survivor or duplicate. Select an entire address timeline per use. Different record assignments or verification states block a proposal. Customer role links are preserved. No customer changes occur at submission.

An independent internal reviewer needs customers.fetch and customers.approve. Grant the latter explicitly through Roles for the reviewer in a disposable demonstration. Fetch pending proposals with GET /api/customers/merges. POST the proposal revision string to /api/customers/merges/{id}/approve or /reject with a reason for rejection. The API checks current authorisation and both revisions under transaction locks. Conflicts return 409. A stale proposal cannot be decided. Recompare and submit a new proposal if needed.

After approval, fetching the old reference returns the survivor with a Content-Location header subject to the same access checks. Updates must target the survivor. History and old references remain available to the database. Merge reversal is outside this workflow. Test only with fictional data on a disposable stack.

### Database calls

Use only CommandType.StoredProcedure for application calls, including advisory locks. For multi-row outputs Dapper binds named parameters and Npgsql maps PostgreSQL composite arrays to typed rows. Keep result type fields aligned with the registered models. Apply migrations before restarting the API. Integration fixtures use separate administrative connections to verify storage and rollback.

### Personal relationships

GET /api/customers/{reference}/personal-relationships returns accessible links for both endpoints, including ended and scheduled periods. The type describes the related person from the current customer's perspective. Spouse and Partner are symmetric. Parent and Child are reciprocal, as are Dependant and DependsOn. These labels confer no policy rights.

Internal users with customers.fetch and customers.edit may POST relatedReference, type, effectiveFrom and optional effectiveUntilExclusive. PUT the same fields and revision to /api/customers/{reference}/personal-relationships/{id} to amend or end a relationship. Both views share one identifier and revision. Keep the same related customer. Use the current references for writes. A successful save returns 204. A stale revision, retired reference or overlapping same-type link returns 409.

Merge comparisons include personal link revisions. Direct links between proposed duplicates and overlapping matching links to a third customer block the merge. An approved merge transfers other personal links to the survivor and archives the old endpoints.
