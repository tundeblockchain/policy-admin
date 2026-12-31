# Application acceptance suite

Run from the repository root with .NET 10 SDK and runtime, Docker running local Linux containers, Node 24 and npm. Allow downloads of NuGet packages, container images, npm dependencies and the Playwright browser. On Linux install Chromium's system dependencies first. No local database, Firebase project or credentials are required.

```sh
dotnet test tests/Acceptance.slnx
```

To use installed Microsoft Edge instead of downloading Chromium, set `PAS_BROWSER=edge` in the test process. For example in PowerShell:

```powershell
$env:PAS_BROWSER = 'edge'
dotnet test tests/Acceptance.slnx
```

## Coverage

- The solution includes the API xUnit tests for token rejection, access, profile refresh and readiness.
- DatabaseTests runs [the SQL assertions](../database/verify.sql), migration replay and rollback, a real two-writer conflict and a dump-and-restore comparison.
- ReadinessTests checks missing migrations and grants, stops PostgreSQL and checks recovery with the same API process.
- AdministrationTests verifies role assignment, immediate grant revocation, stale updates, concurrent last-administrator protection and actor history through the API and database.
- ApprovalTests, ApprovalMaximumTests and DecisionTests cover the configured maximum, checker eligibility, referral and amendment, concurrent outcomes, stale revisions and the event-linked audit history. The browser journeys exercise approval, rejection, referral, resubmission and withdrawal across signed-in users.
- BrowserTests installs locked npm dependencies, runs frontend formatting, lint, Vitest, TypeScript and production build checks, then launches [Playwright](browser.mjs) against Vite, the API, Firebase Auth emulator and migrated PostgreSQL. Independent browser contexts exercise denial, staff and broker switching, account navigation, sign-out, browser Back, a permission override attempt and retry. The administration journey creates and revokes a role and checks denial for the second brokerage.

Run one suite per checkout. npm replaces node_modules. A running API can lock build outputs on Windows. The [API](../backend/README.md) and [database](../database/README.md) guides include focused test commands.

For a browser-only repeat after a successful full run with unchanged dependencies, run the following in PowerShell. Omit the reuse flag for a clean run.

```powershell
$env:PAS_REUSE_NODE_MODULES = '1'
try {
    dotnet test tests/PolicyAdmin.AcceptanceTests.csproj --filter FullyQualifiedName~BrowserTests
} finally {
    Remove-Item Env:PAS_REUSE_NODE_MODULES
}
```

## Isolation and recovery

Testcontainers provisions disposable resources with random credentials and loopback ports. Playwright routes emulator traffic to the test instance and rejects third-party requests. No screenshots, traces or saved login state are required. Each test disposes its resources. Leave the Testcontainers resource reaper enabled for cleanup after interruption.

The separate [repository checker](../docs/engineering/checks.md) still uses Python. Application tests run without it.
