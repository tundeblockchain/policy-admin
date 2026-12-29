# Policy Admin

A public portfolio project for a configurable, single-tenant policy administration system. The first product is UK level term assurance for staff and brokers. Application directories are placeholders.

Start with the [product decisions](docs/requirements/README.md) and [Sprint 1 plan](docs/engineering/sprint-1.md). The [local setup](docs/engineering/local.md) starts PostgreSQL and Firebase Auth for development. Application screens and API endpoints are planned separately.

## Start a team session

Open this repository in a trusted Codex session. The main chat coordinates work. The seven [custom roles and 24 skills](docs/engineering/team.md) are available on demand. For a read-only planning exercise, try the following request.

> Use the orchestrator and reviewer agents to check the Sprint 1 plan for unresolved dependencies. Report findings without making changes.

See [working agreements](AGENTS.md), [architecture](docs/architecture/README.md) and [requirements](docs/requirements/README.md). To reuse the team, copy .codex, .agents, AGENTS.md and docs/engineering, then supply your own architecture and requirements.

## Hosting options

The target is roughly £20 per month for one hosted environment. This is a budget goal pending a regional estimate. The [planned single-instance design](docs/architecture/README.md) keeps operations small but shares a failure domain between the API and database.

For an enterprise deployment, run multiple ECS Fargate tasks behind an Application Load Balancer across availability zones and move PostgreSQL to Amazon RDS Multi-AZ. This allows independent scaling and managed database failover. Estimate compute, load balancing, networking, database and storage costs separately before adopting it.
