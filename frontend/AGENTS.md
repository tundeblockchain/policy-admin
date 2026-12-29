# Frontend changes

Run `npm ci` from frontend on a clean checkout and `npm run check` before handoff. CI requires formatting, zero lint warnings, passing tests, TypeScript and a warning-free production build. Use `npm run format` to apply formatting. Generate lockfile changes through npm.

## Design and review

- Keep handwritten JS and TS files, including tests and tooling, at 150 lines or fewer including comments and blanks. Split by responsibility before reaching the limit.
- Use named functional components with typed props and a single purpose. Prefer MUI theme tokens and responsive sx. Check keyboard navigation, visible focus and small screens.
- Avoid useEffect and useLayoutEffect, including aliases. Derive values during render, reset with keys, handle actions in events, focus with stable callback refs and subscribe with useSyncExternalStore. Memoize only for a measured benefit.
- Keep network calls in typed clients. Validate unknown responses, handle stale results, show recoverable errors and keep sensitive data out of logs. Never assume client-side permissions grant server access.
- Use labelled forms, guard duplicate submissions, keep entered data on failure and focus invalid fields. Use stable identities for changing lists.
- Cover behavior changes and regressions with Vitest and Testing Library. Use userEvent.setup(), accessible queries and awaited UI changes. Restore mocks and avoid timers for synchronization. Add end-to-end coverage for critical flows when available.
- Review these behaviors manually where static checks cannot prove them. Fix violations at source without disabling rules.
