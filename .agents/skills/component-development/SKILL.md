---
name: component-development
description: Build Material UI components.
---

# Build Material UI components

Define typed props, controlled state, theme tokens and accessible names.

Read the frontend's local instructions and lint configuration before editing. Check file length after formatting and split components by responsibility. Derive values in render, handle actions in events and use stable callback refs for focus. Use external store subscriptions for shared mutable data.

Keep transport and validation outside the view. Guard repeated submissions and preserve user input on failure. Verify focus, responsive layout and recovery paths with the project's quality checks.

Follow the repository folder conventions. Separate page orchestration, shared layout, focused components, state and transport. Keep state and API modules independent of views.

Avoid magic numbers. Use theme tokens for shared design values. Obtain configurable business limits from the server and keep precision validation separate. Never duplicate a server default in a form.

## Verification and handoff

Test keyboard operation, disabled behavior and events with role-based assertions.
