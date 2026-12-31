# Local services for PAS-7

Use Docker Engine with Linux containers and Compose v2.39 or later. On Windows, use a running Docker Desktop Linux engine. Ensure loopback ports 5432 and 9099 are available. The first build needs internet access. Node 22 and .NET 10 are for later app development. Only Docker is needed to run these services.

From the repository root create an ignored .env once. This command requires Node 22 and refuses to overwrite an existing file. Alternatively copy .env.example to .env and supply separate random local values of at least 16 characters.

```sh
node -e "const key=()=>require('node:crypto').randomBytes(24).toString('hex');require('node:fs').writeFileSync('.env','PAS_DB_PASSWORD='+key()+'\nPAS_DEMO_PASSWORD='+key()+'\n',{flag:'wx',mode:0o600})"
docker compose up --build --wait
docker compose ps
```

Both services should be healthy. The database probe checks PostgreSQL availability. The Auth probe checks all five identities. Run the following commands to check a database connection, verify the demo users and repeat startup.

```sh
docker compose exec -T postgres psql -U pas_local -d policy_admin -c "select 1"
docker compose exec -T auth node fixtures.mjs check
docker compose exec -T auth node fixtures.mjs smoke
docker compose up --wait
docker compose exec -T auth node fixtures.mjs smoke
docker compose down
```

Normal shutdown preserves the named PostgreSQL volume. Keep the same database password across restarts. Auth state is disposable and reconstructed on startup. If startup fails, inspect docker compose ps and docker compose logs locally. Check for port conflicts or missing environment values before retrying. Never share the environment file or raw logs.

## Auth-only development without Docker

Use Node 24.14 and npm. From the repository root run the following in PowerShell. The local launcher expects the emulator host to match the loopback address exactly. These settings apply only to the current terminal.

```powershell
Set-Location infrastructure/local/auth
npm.cmd ci --ignore-scripts --no-audit --no-fund
$env:FIREBASE_AUTH_EMULATOR_HOST = '127.0.0.1:9099'
$env:PAS_DEMO_PASSWORD = [guid]::NewGuid().ToString()
npm.cmd start
```

Wait for "Synthetic Auth identities ready". To run the sign-in smoke test in another PowerShell terminal, set the same two environment variables there using the first terminal's local demo password, then run npm.cmd run smoke in the same folder. Stop the emulator with Ctrl+C before starting Compose. This path tests authentication only. Database access and API permissions are separate checks.

## Identity contract

Use Firebase project demo-policy-admin and the email/password provider on 127.0.0.1 port 9099. Read PAS_DEMO_PASSWORD locally for interactive sign-in. Never embed it in the frontend. No live Firebase project or service account is needed.

| Email | Emulator UID | Expected API fixture after demo migrations |
| --- | --- | --- |
| staff@example.test | pas-staff | Internal staff, dashboard.view and internal.view, null brokerage |
| broker@example.test | pas-broker | Broker, dashboard.view, demo-brokerage-a only |
| admin@example.test | pas-admin | System Administrator, Users and Roles screens |
| broker-b@example.test | pas-broker-b | Broker Read-Only, demo-brokerage-b only |
| unmapped@example.test | pas-unmapped | No database mapping, authenticated profile request returns 403 |

Rebuild the local Auth image after fixture changes. Use an unmodified demo database for the role seed migration. Never reset a populated database to apply demo fixtures.

These are fictional demo grants. The API must resolve scope from PostgreSQL after verifying identity. The pas_local bootstrap user is for local database setup only. PAS-15 adds Liquibase, application roles and mappings. PAS-7 does not start the API or UI.

For the maker and checker roles, see [reviewing a product or rate version](../requirements/publication-review.md).
