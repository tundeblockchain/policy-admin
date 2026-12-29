---
name: unit-testing
description: Write focused unit tests.
---

# Write focused unit tests

Select observable outcomes, boundaries and errors. Control time and external dependencies.

For React, use userEvent.setup() per interaction test. Query controls by role and accessible name or label. Await visible changes instead of sleeping. Cover keyboard focus, pending requests, failure and retry. Mock external boundaries and restore mocks between tests. Use table-driven cases for pure transformations.

## Verification and handoff

Run xUnit or Vitest and confirm regression tests fail on the faulty version when available.
