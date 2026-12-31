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

## Stacked pull requests

For work spanning layers, open a small PR per independently testable part. A typical stack looks like this.

| Review order | Branch | Initial PR base |
| --- | --- | --- |
| 1. Database and migration tests | `stack/PAS-123/database` | `main` |
| 2. Backend and API tests | `stack/PAS-123/backend` | `stack/PAS-123/database` |
| 3. Frontend and browser tests | `stack/PAS-123/frontend` | `stack/PAS-123/backend` |

Skip untouched layers. Split large layers further when useful. Keep each layer compatible with the preceding application and include its own tests. Independent changes can target `main` directly.

- Create the first branch from `main`. Create each subsequent branch from its immediate parent's committed tip and target that parent in the PR. Only the first PR targets `main` initially.
- Include focused comments in backend and frontend code explaining decisions that are easy to miss, such as permission checks, version selection and state transitions.
- Show review order, dependencies and the exact comparison in each PR. Check the diff against its immediate base. Run integration checks on the combined stack.
- Agents open PRs and leave merging to the owner. The owner merges from the bottom up. Never merge a child into a feature branch.
- After a parent merges, retarget the next PR to `main` before deleting its parent branch. Verify that the diff still contains only that layer. If the parent was squashed or rebased, transplant only the child commits and update dependent branches in order.
- Recheck the updated diff, independent review and green CI against the current base before merging. Preserve others’ commits and coordinate any history rewrite.

## Progressive autonomy

1. **Current** — Agents prepare changes and review evidence. The owner controls merges and deployments. See [repository checks](checks.md).
2. **Enforced checks** — Configure GitHub rules to require PRs, passing applicable build, test and security checks, independent review and stale approval dismissal. Protect deployment environments separately. Verify with a deliberately failing test PR before relying on enforcement.
3. **Limited automatic merges** — Only after a separate owner decision, allow low-risk changes through enforced checks on the exact head. Exclude auth, sensitive data, migrations, infrastructure, workflows and governance. Block missing checks, unresolved findings and conflicting reviews. Log outcomes and disable automatic merging on a gate failure. Retain human deployment approval.
