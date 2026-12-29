# Test strategy and Sprint 1 acceptance

Sprint 1 succeeds when two synthetic users can sign in and see only their own dashboard context, while missing access and unavailable dependencies fail safely. These are planned checks. Application suites will run once the implementation lands.

## Test setup

Use a fresh local or CI stack per run. Start disposable PostgreSQL, apply Liquibase, seed synthetic identities and run Firebase Auth in emulator mode only for local and test profiles. Use an isolated browser context per journey and a distinct database or schema per parallel writer. Destroy test resources after each run. Recreate fixtures and repeat the suite to detect leaked state.

Agree the sign-in provider and fixture grants with the API and UI owners before implementation. Use the [service contract](../architecture/services.md) broker example, an internal user with different permissions, a mapped user without grants, an unmapped identity and a disabled identity. Keep fixture grants out of production. Product defaults and within-brokerage visibility are still open.

## Sprint 1 acceptance checks

| ID | Exercise | Expected evidence |
| --- | --- | --- |
| S1-01 | Run Liquibase on an empty database, repeat, roll back the disposable baseline and reapply. | The repeat has zero pending changes. The rebuilt schema serves both fixture profiles through the approved routine. The API role cannot write directly to tables. |
| S1-02 | Use xUnit to check missing, invalid, expired and wrong-project credentials. Exercise expiry with a fixed clock and verifier fixtures. | Each request returns 401 without querying the profile. Hosted configuration rejects emulator trust at startup. |
| S1-03 | Send authenticated HTTP requests through the API, Dapper and Npgsql to migrated PostgreSQL. Attempt to supply another user's identity or brokerage. | GET /api/me returns only the verified caller's displayName, roles, permissions and brokerageId with no-store caching. Arrays stay arrays. Removing a grant changes the next response. Missing or disabled profiles return 403. A broker without a brokerage is denied. A mapped user with no grants sees no capabilities. |
| S1-04 | Interrupt database access in an isolated stack and restore it. | Liveness stays 200. Readiness and authenticated profile lookup return 503, then recover to 200. Profile errors contain a trace ID and omit tokens, SQL and exception details. |
| S1-05 | Exercise the [database write contract](../architecture/database.md) with two clients editing one revision. Inject a failure after archival in a separate transaction. Retry a deletion using the original request reference. | One update succeeds and one conflicts. A failed transaction leaves no partial archive, audit or event. Deletion preserves the archive and replay creates no duplicate history. |
| S1-06 | In Vitest, simulate double submission, an expired session, a 403, offline recovery and a late staff response after switching to a broker. | One sign-in request is sent. A 401 permits one refresh and retry, a second requires sign-in. A 403 shows denial without retry. Manual retry restores service without exposing stale privileges. |
| S1-07 | In Playwright, visit /account signed out, sign in, inspect the dashboard, open the account, reload, sign out and navigate Back. Repeat with the broker and try the unmapped identity. | Protected content stays hidden until identity resolves. Both permitted identities match their API profiles. Sign-out clears protected views. The unmapped identity sees denial with sign-out available. |
| S1-08 | Exercise the [frontend](../architecture/frontend.md) with keyboard navigation at 360 px and 1280 px and manually inspect 200% zoom. | Headings receive focus on route changes, Escape closes the narrow drawer and restores focus, and content remains readable without horizontal page scrolling. |

## Verification and handoff

Keep xUnit and Vitest units beside the components they exercise. Keep cross-service fixtures and Playwright journeys under tests/. Use accessible role locators and observable outcomes. Record the revision, test commands, pass and failure counts, skipped cases and manual checks in the PR. Exclude credentials, bearer headers, session files and private logs from artifacts. Reproduce a failure with its original fixture before changing the implementation, then rerun the affected suite and the complete journey.

## Cross-module regression priorities

Carry these scenarios into the corresponding [product milestones](../requirements/README.md).

- **Permissions** — A broker cannot discover another brokerage's customer through search, direct lookup, duplicate detection, dashboards or exports. Confirm this when record endpoints exist. A profile test alone cannot demonstrate record isolation.
- **History** — A cancellation entered on 10 July effective 30 June changes the corrected June report while preserving the original processing-cutoff result. Check claims against cover at the event date.
- **Money** — Return a £75 collection allocated £30 and £45. Check both arrears balances, £7.50 of commission reversal and balanced postings. Replay the return and assert no duplicate financial or communication effects.
- **Joint cover** — Settle one £50,000 critical illness claim against £250,000 life cover. Verify £200,000 remains for accelerated cover and £250,000 for additional cover. A second life cannot consume the same exhausted benefit.
