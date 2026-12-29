# Delivery plan

Sprint 1 ends with a repeatable local demonstration and pull request checks. Hosting is a later milestone. The [repository check](checks.md) is the only existing gate. The steps below describe work to implement.

## Local environment

1. Provide a Docker Compose setup with pinned PostgreSQL, Liquibase and Firebase Authentication emulator dependencies. Document the required Docker, .NET 10 and Node versions, a single startup command and a clean shutdown procedure. Bind development ports to loopback. Keep local overrides out of Git and supply a placeholder-only environment example.
2. Wait for PostgreSQL health, run Liquibase once with a migration identity and fail startup on migration errors. Use a separate, restricted API identity. Load repeatable synthetic fixtures for an internal user, a broker and an unassigned identity. Align emulator UIDs with the [database mappings](../architecture/database.md).
3. Launch the .NET API and Vite client against local dependencies. Use the same emulator project identifier for both. Permit emulator trust only in explicit local and test environments. Refuse to boot a hosted API with emulator trust enabled.

## Sprint 1 demonstration

| Exercise | Pass condition |
| --- | --- |
| Start from a clean checkout, then restart | Both probes return 200. The second startup applies no duplicate migrations or fixtures. |
| Sign in and switch users | Internal and broker dashboards reflect the respective [profile contract](../architecture/services.md). Signing out removes prior account data. |
| Call the profile endpoint without credentials, then as an unassigned user | The API returns 401 and 403 respectively. No privileged content appears. |
| Stop PostgreSQL during a valid session | Liveness remains 200. Readiness and authenticated profile lookup return 503. Restore PostgreSQL and verify readiness and access recover. |
| Interrupt a disposable migration | Startup fails visibly. Inspect the migration state, repair the fixture and reapply on an isolated database before retrying. Preserve persistent volumes during ordinary shutdown. |

## Pull request gates

Keep **Repository quality** stable. Add locked dependency restores, the React production build, Vitest, .NET build and xUnit, fresh and repeat Liquibase migration checks, and Playwright against the isolated stack. Capture the revision, check results and sanitised failure evidence. Tear down test resources even on failure.

Use read-only PR permissions and actions pinned by commit. Fork checks must run without release credentials, cloud access or deployment jobs. Prove a deliberate failure blocks the new aggregate check, fix it and verify a passing run before requiring that check on main. Keep owner review for merges.

## Later hosted release and recovery

Use one hosted environment with Netlify serving the frontend and one EC2 ARM64 host running Nginx, the API and PostgreSQL under Compose. This shares a failure domain. Before provisioning, estimate monthly regional compute, disk, public IPv4, transfer, ECR, private S3 backups and documents, and any paid frontend or identity usage against the approximate £20 target. Record usage assumptions and obtain an owner decision on excess cost.

Validate Terraform and inspect the plan for recreation, data loss and permission changes. Keep state and plans private. Verify every runtime image on ARM64, including native dependencies. Restrict GitHub Actions OIDC to the repository and approved environment. Promote the tested API image by ECR digest and record the matching frontend build, schema version, previous versions and successful backup restore evidence. Obtain owner approval for the exact deployment.

After rollout, check both probes and exercise sign-in and sign-out. Stop on failure. Restore the prior compatible frontend and API builds. For incompatible schema changes, pause writes and review a forward repair or a tested restore into a separate database before cutover. Verify record counts, audit links and readiness before resuming. Backups alone do not demonstrate recovery.
