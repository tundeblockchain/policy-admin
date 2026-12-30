---
name: api-development
description: Implement HTTP endpoints.
---

# Implement HTTP endpoints

Define request and error examples. Validate identity, resource access and input before mutation.

Read the repository's architecture conventions first. Keep controllers focused on HTTP binding, authenticated caller context and response mapping. Inject service interfaces and delegate business decisions. Preserve routes, validation errors, cache headers and cancellation when moving endpoints.

## Verification and handoff

Test success, invalid input, forbidden access and missing resources.
