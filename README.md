# Policy Admin

A public portfolio project for an insurance policy administration system. This checkout contains the engineering team setup. Application directories are placeholders.

## Start a team session

Open this repository in a trusted Codex session. The main chat coordinates work. The seven [custom roles and 24 skills](docs/engineering/team.md) are available on demand. Try this first planning request.

> Use the orchestrator and reviewer agents to draft and challenge a first sprint for Policy Admin. Identify missing business decisions. Keep the backlog local and make no changes.

See [working agreements](AGENTS.md), [architecture](docs/architecture/README.md) and [requirements](docs/requirements/README.md). To reuse the team, copy .codex, .agents, AGENTS.md and docs/engineering, then supply your own architecture and requirements.

## Hosting options

The target is roughly £20 per month for one hosted environment. This is a budget goal pending a regional estimate. The [planned single-instance design](docs/architecture/README.md) keeps operations small but shares a failure domain between the API and database.

For an enterprise deployment, run multiple ECS Fargate tasks behind an Application Load Balancer across availability zones and move PostgreSQL to Amazon RDS Multi-AZ. This allows independent scaling and managed database failover. Estimate compute, load balancing, networking, database and storage costs separately before adopting it.
