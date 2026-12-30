# Sprint 1 acceptance suite

Run from a clean checkout containing the PAS-19 dashboard. Use Python 3.11+, .NET 10 SDK and runtime, Node 24 with npm, and Docker with Linux containers and Compose v2.39+. Allow downloads of packages, container images and the Playwright browser. On Linux install Chromium's operating system dependencies first. Run one suite at a time per checkout. npm replaces node_modules and an active API can lock the Debug build on Windows.

```sh
python tests/run.py
```

On Windows with Microsoft Edge installed, use `python tests/run.py --edge` to skip Chromium installation. For a second browser run after a successful build and dependency install, append `--browser-only`. Omit this flag after code changes to prevent testing a stale build.

## Expected checks

1. Build the API with warnings as errors and run xUnit tests for identity rejection, brokerage scope, profile refresh and readiness.
2. Run [database verification](../database/README.md) and [API verification](../backend/README.md). These use separate disposable PostgreSQL projects for migrations, rollback, grants, actual outage and reconnect.
3. Install locked frontend and test dependencies. Run formatting, lint, Vitest shell and permission tests, TypeScript and the production build.
4. Start another private PostgreSQL database with Liquibase demo fixtures, a restricted API login and the Firebase Auth emulator. Playwright uses the local Vite application and actual API with three independent browser contexts.
   - An unmapped user receives 403 and remains denied on direct navigation.
   - Anonymous users return to login. Staff retain the correct dashboard after reload. Signing out and switching to the broker removes internal capabilities, including after a URL override attempt.
   - One deliberately interrupted browser request hides the previous profile. Retry must load the real broker dashboard.

## Isolation and recovery

Ports and credentials are generated at runtime. Do not supply a production project, connection string or demo credentials. The browser routes emulator traffic to the disposable instance and rejects third-party requests. No screenshots, traces or saved authentication state are required. A browser failure reports the journey and step without printing request or input values.

Normal exit removes test containers and volumes. If interrupted externally, inspect the generated `pas20-...` project in Docker Desktop and remove only that project's resources. Rerun the complete suite on a clean checkout.
