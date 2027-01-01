# Repository and application checks

The **Quality** workflow runs one required job, **Repository quality**, on pull
requests targeting `main` or `stack/**` and pushes to `main`. Every selected step must pass.
The job compares the proposed merge against the PR's immediate base. Moving a file
counts both its old and new paths. The job summary records the selected scope.

| Changed paths on a PR | Checks in addition to repository validation |
| --- | --- |
| Only docs, root README or AGENTS, or tests README | None |
| `frontend/` | Frontend checks only |
| `backend/` or non-browser C# tests | .NET build, unit and integration tests, including database checks |
| `database/` or DatabaseTests.cs | Database migration, concurrency and restore tests using the .NET harness |
| Playwright scripts in tests or BrowserTests.cs | Browser journeys using the .NET harness, Vite and Chromium. Include frontend checks if frontend code changed |
| Frontend or browser plus backend or database, shared tooling, unknown paths or empty diff | Full suite |

Changes to the shared Database.cs fixture also run backend integration tests for API grants.
Documentation can accompany a layer without widening its scope. Pushes to `main`
always run the full suite. Separate frontend and backend PRs can therefore reveal
integration failures after merge. Run the full suite locally before merging contract
changes. Test the routing rules with `node --test scripts/quality-scope.test.mjs`.

| Step | What blocks the job |
| --- | --- |
| Repository | Whitespace errors on changed lines, invalid team settings or broken local Markdown links |
| Frontend | Lockfile mismatch, formatting differences, lint warnings or errors, failed Vitest cases, type errors or production build warnings and errors |
| .NET | Restore errors or warnings and errors during the API and test build |
| Acceptance | Browser installation failure, failed xUnit or Moq checks, missing test discovery, Testcontainers failures or failed Playwright journeys |

The hosted Ubuntu 24.04 x64 runner uses Node 24 and .NET 10. Docker runs
disposable PostgreSQL, Liquibase and Firebase Auth containers with synthetic
data. The job has a 30-minute limit. Keep the runner's Docker daemon and
Testcontainers cleanup enabled. This job does not validate ARM64 deployment.

Use `pull_request` for untrusted code. Checkout does not persist credentials.
The workflow has read-only contents permission, uses actions pinned by commit,
and requires no repository secrets, cloud credentials or deployment environment.

## Local verification

Run these commands from the repository root with Python 3.11 or newer.
Stage new files first so that Git can resolve links to them.

```sh
git diff --check origin/main
python -I scripts/check_repository.py
```

The Python checker parses agent TOML, checks the review sandbox and skill
inventory, and verifies local inline Markdown links. External URLs and heading
anchors are outside this check.

Run the [application acceptance suite](../../tests/README.md) with
`dotnet test tests/Acceptance.slnx`. Python is only needed for the repository checker.
CI performs both locked npm installs, `npm run check` and the Chromium install
explicitly. Only the subsequent test step sets `PAS_REUSE_NODE_MODULES=1` to
avoid running those commands twice.

## Verify failure and recovery

1. On a disposable branch containing the workflow, add a public xUnit fact
   under `backend/PolicyAdmin.Api.Tests` calling
   `Xunit.Assert.Fail("Intentional PAS-21 probe")`. Open a test PR targeting
   `main`. Never merge the probe.
2. Verify that the test fails in the backend test step, **Repository quality** is red
   and GitHub reports the required check blocking merge. A setup failure
   does not prove propagation of a failing test.
3. Remove the fact in a second commit on the same branch. Confirm the new
   run passes all steps. Record both commit IDs and run links, then close the
   disposable PR. Only record sanitised evidence.

## Required-check rollout

Keep **Repository quality** as the sole required check during rollout. It
already gates merges, so no branch protection change is needed. If jobs are
split later, verify each new check on a PR before requesting owner approval
to require it. Keep the old check until the new gates have demonstrated both
failure and recovery. To recover from a workflow regression, restore the
previous workflow in a reviewed PR while preserving the required job name.

## Merging

Main requires a pull request, an up-to-date branch, a passing GitHub Actions
check and resolved conversations. These rules apply to administrators too.
Force pushes and deletion are disabled. With one writer, the required GitHub
approval count is zero. The owner still decides whether to merge. Record that
decision and seek independent review before merging. When a second eligible
reviewer joins, revisit the required approval count.

If a check fails, open its job log, reproduce locally and push a fix on the
same branch. If a check is missing, inspect Actions permissions and the job
name. Keep the required check name stable when changing the workflow.
Before retiring the workflow, replace or remove the matching required check
in branch protection so future pull requests can merge.
