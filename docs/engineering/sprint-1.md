# PAS Sprint 1 · Application foundations

**Demo goal** — Start a clean local stack, sign in as a staff member and then a broker, and show that each sees only the access returned for their identity. Demonstrate safe denial, recovery and sign-out. The [Jira backlog](https://tundetunde000.atlassian.net/jira/software/projects/PAS/boards/71/backlog) holds the work items. This plan does not start the sprint or commit the team to dates.

## Delivery sequence

| Order | Jira story | Lead | Evidence for review |
| --- | --- | --- | --- |
| 1 | [PAS-7](https://tundetunde000.atlassian.net/browse/PAS-7) Local environment | DevOps | One documented startup command, healthy disposable services and clean shutdown |
| 2 | [PAS-15](https://tundetunde000.atlassian.net/browse/PAS-15) Database | Database | Repeatable migration, restricted API role and atomic history tests |
| 2 | [PAS-17](https://tundetunde000.atlassian.net/browse/PAS-17) App shell | Frontend | Responsive navigation and keyboard access |
| 3 | [PAS-16](https://tundetunde000.atlassian.net/browse/PAS-16) API | Backend | Liveness and readiness respond differently during database failure |
| 4 | [PAS-18](https://tundetunde000.atlassian.net/browse/PAS-18) Authentication | Backend and frontend | Verified Firebase identity, protected profile and session cleanup |
| 5 | [PAS-19](https://tundetunde000.atlassian.net/browse/PAS-19) Dashboard | Frontend | Staff and broker views match their server-provided permissions |
| 6 | [PAS-20](https://tundetunde000.atlassian.net/browse/PAS-20) Journey tests | Tester | Repeatable success, denial and outage demonstrations |
| 6 | [PAS-21](https://tundetunde000.atlassian.net/browse/PAS-21) CI | DevOps | Build and test the proposed revision and show a failing test blocks acceptance |

Start writing tests and preparing CI as soon as the project skeletons exist. Complete the integrated checks in the final step. The orchestrator reconciles dependencies and the reviewer assesses the exact revision before owner approval.

## Before implementation

Use [email/password demo identities](local.md) for internal, brokerage-scoped and denied access. Use the [service contract](../architecture/services.md) for response shapes, the [database plan](../architecture/database.md) for persistence and the [frontend design](../architecture/frontend.md) for routes and error states. Fixtures exercise the boundary without establishing permanent business permissions.

## Demo and exit criteria

1. Follow the [delivery plan](delivery.md) from a clean checkout. Apply migrations twice and verify that the second pass makes no changes.
2. Demonstrate staff and broker dashboards using separate sessions. Sign out and use Back to confirm protected content stays hidden.
3. Try an unmapped identity, interrupt the database and restore it. Show that access denial and temporary failure produce distinct results.
4. Attach the [eight acceptance checks](testing.md), build results, remaining risks and recovery instructions to implementation reviews. Retain the existing repository check. Do not claim a new required GitHub check until verified remotely.

Customer records, policy workflows, production authentication, hosting and deployment are outside this sprint. User activity and access auditing remain deferred. Business change history is in scope.

## Backlog at planning time

Only M1 is in Sprint 1. Later milestones group related work and do not each imply a single sprint. Resolve the [open product decisions](../requirements/README.md#open-decisions) before scheduling dependent work.

| Epic | Milestone | Stories |
| --- | --- | --- |
| [PAS-2](https://tundetunde000.atlassian.net/browse/PAS-2) | M1 — Application foundations | 8 |
| [PAS-3](https://tundetunde000.atlassian.net/browse/PAS-3) | M2 — User management, permissions and navigation | 3 |
| [PAS-4](https://tundetunde000.atlassian.net/browse/PAS-4) | M3 — Customer management and Customer 360° | 3 |
| [PAS-5](https://tundetunde000.atlassian.net/browse/PAS-5) | M4 — Product configuration and rating engine | 4 |
| [PAS-6](https://tundetunde000.atlassian.net/browse/PAS-6) | M5 — Quotation management | 3 |
| [PAS-8](https://tundetunde000.atlassian.net/browse/PAS-8) | M6 — Applications and underwriting | 4 |
| [PAS-9](https://tundetunde000.atlassian.net/browse/PAS-9) | M7 — Policy issuance and servicing | 4 |
| [PAS-10](https://tundetunde000.atlassian.net/browse/PAS-10) | M8 — Financial accounts, collections and commissions | 6 |
| [PAS-11](https://tundetunde000.atlassian.net/browse/PAS-11) | M9 — Documents and communications | 3 |
| [PAS-12](https://tundetunde000.atlassian.net/browse/PAS-12) | M10 — Claims management | 4 |
| [PAS-13](https://tundetunde000.atlassian.net/browse/PAS-13) | M11 — Reporting, management information and audit | 4 |
| [PAS-14](https://tundetunde000.atlassian.net/browse/PAS-14) | M12 — End-to-end verification and release readiness | 2 |
