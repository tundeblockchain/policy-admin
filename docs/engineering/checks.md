# Repository checks

Run these commands from the repository root with Python 3.11 or newer.
Stage new files first so that Git can resolve links to them.

```sh
git diff --check origin/main
python -I scripts/check_repository.py
```

GitHub Actions runs **Repository quality** on pull requests to main and pushes
to main. It checks changed lines for whitespace errors, parses agent TOML,
checks the reviewer sandbox setting and skill inventory, and verifies inline
Markdown links to local files. Use relative file links. External URLs and
heading anchors are outside this check. The workflow also runs the frontend checks.
Run the [application acceptance suite](../../tests/README.md) separately with
`dotnet test tests/Acceptance.slnx`. Python is only needed for the repository checker.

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
