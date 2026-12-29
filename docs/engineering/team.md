# Engineering team

| Role | Procedures |
| --- | --- |
| orchestrator | [jira-management](../../.agents/skills/jira-management/SKILL.md), [sprint-planning](../../.agents/skills/sprint-planning/SKILL.md), [task-delegation](../../.agents/skills/task-delegation/SKILL.md) |
| frontend | [component-development](../../.agents/skills/component-development/SKILL.md), [screen-development](../../.agents/skills/screen-development/SKILL.md), [api-integration](../../.agents/skills/api-integration/SKILL.md) |
| backend | [api-development](../../.agents/skills/api-development/SKILL.md), [dapper-repositories](../../.agents/skills/dapper-repositories/SKILL.md), [business-logic](../../.agents/skills/business-logic/SKILL.md) |
| database | [liquibase-migrations](../../.agents/skills/liquibase-migrations/SKILL.md), [postgresql-development](../../.agents/skills/postgresql-development/SKILL.md) |
| devops | [terraform](../../.agents/skills/terraform/SKILL.md), [ci-cd](../../.agents/skills/ci-cd/SKILL.md), [application-deployment](../../.agents/skills/application-deployment/SKILL.md) |
| tester | [unit-testing](../../.agents/skills/unit-testing/SKILL.md), [integration-testing](../../.agents/skills/integration-testing/SKILL.md), [e2e-testing](../../.agents/skills/e2e-testing/SKILL.md) |
| reviewer | [code-review](../../.agents/skills/code-review/SKILL.md), [security-review](../../.agents/skills/security-review/SKILL.md), [merge-readiness](../../.agents/skills/merge-readiness/SKILL.md) |
| shared | [git-workflow](../../.agents/skills/git-workflow/SKILL.md), [documentation](../../.agents/skills/documentation/SKILL.md), [risk-assessment](../../.agents/skills/risk-assessment/SKILL.md), [skill-improvement](../../.agents/skills/skill-improvement/SKILL.md) |

The project requests four concurrent threads and two levels of delegation. Runtime limits may reduce concurrency. The orchestrator can sequence specialists. Reviewers work read-only. Model selection inherits session defaults.

## Jira and GitHub

Use Atlassian MCP when connected. Confirm the PAS project and read permissions before relying on Jira. Keep local drafts until issue writes are authorized. Record issue key, outcome, exclusions, acceptance examples, dependencies and evidence. Link the branch and PR to the issue. Verify remote status before reporting completion.

For implementation, branch from the agreed base, use the PR template and ask an independent reviewer to examine the exact revision. Recheck after new commits. Record the owner decision separately for each release target.

## Progressive autonomy

1. **Current** — Agents prepare changes and review evidence. The owner controls merges and deployments. These instructions are local. No remote protections have been configured here.
2. **Enforced checks** — Configure GitHub rules to require PRs, passing applicable build, test and security checks, independent review and stale approval dismissal. Protect deployment environments separately. Verify with a deliberately failing test PR before relying on enforcement.
3. **Limited automatic merges** — Only after a separate owner decision, allow low-risk changes through enforced checks on the exact head. Exclude auth, sensitive data, migrations, infrastructure, workflows and governance. Block missing checks, unresolved findings and conflicting reviews. Log outcomes and disable automatic merging on a gate failure. Retain human deployment approval.
