---
name: business-logic
description: Implement domain rules.
---

# Implement domain rules

Build a decision table from accepted examples. Flag undefined rounding and time boundaries.

Put business rules in service implementations behind explicit interfaces. Keep them independent of HTTP and database drivers. When a decision depends on mutable data, evaluate it against the locked state used for the write. Test denied actions, concurrent changes and cancellation.

## Verification and handoff

Cover each branch and adjacent boundary with deterministic tests.
