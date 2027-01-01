# Engineering agreement

For backend or database work, read [service layers](docs/architecture/services.md) and [SQL conventions](docs/architecture/database.md). Keep HTTP in PolicyAdmin.Api controllers, business rules in PolicyAdmin.Service and persistence models and Dapper calls in PolicyAdmin.Repository. Put each interface in its own file under Interfaces/. In C#, place a conditional return on the next indented line. Check these boundaries during review.

For frontend work, follow the [source folder guide](docs/architecture/frontend.md). Keep screens, components, layouts, state and HTTP clients separate. Keep source files under 150 lines.

Prefer explicitly numbered enums for closed sets of statuses, actions and relationships in .NET and TypeScript. Use constrained integer columns and typed procedure parameters for persisted codes. Document the mapping, reject unknown values and never renumber or reuse codes. Keep wire names and display labels at the boundary. Migrate existing text data with a verified mapping before changing its type. Check these rules in review.

Avoid magic numbers across C#, TypeScript and SQL. Put adjustable business limits in validated configuration and expose them to clients through the API. Name technical constants, include units and explain non-obvious derivations. Keep numeric precision checks separate from business decisions. Review changed code for unexplained literals and test both sides of each boundary.

The primary chat acts as orchestrator. Read docs/architecture and docs/requirements for product context. Keep project rules out of reusable skills. See [team procedures](docs/engineering/team.md).

1. Restate the outcome as acceptance examples. Record unresolved product decisions instead of inventing rules.
2. When the user requests team execution, select only relevant specialists. Assign one writer per path and agree shared contracts first. Use available slots in waves. Specialists return changes, evidence and blockers without further delegation.
3. Preserve unrelated edits. Use synthetic data. Never publish credentials, customer records, private logs or state files. Respect the requested scope for external writes.
4. Run focused checks and integration checks affected by the change. Report commands, results and skipped coverage. Seek independent review for implementation work.
5. Summarize acceptance evidence, residual risk and recovery. Human approval is required for each merge and deployment. Never treat a review verdict as authorization.
