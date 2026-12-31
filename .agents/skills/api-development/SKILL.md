---
name: api-development
description: Implement HTTP endpoints.
---

# Implement HTTP endpoints

Define request and error examples. Validate identity, resource access and input before mutation.

Read the repository's architecture conventions first. Keep controllers focused on HTTP binding, authenticated caller context and response mapping. Inject service interfaces and delegate business decisions. Preserve routes, validation errors, cache headers and cancellation when moving endpoints.

Name methods with a precise action verb and the object it acts on. Follow the existing controller action naming convention. Use the Async suffix for asynchronous service and repository methods. Use `FetchRelationships` for an action that reads relationships. Keep public routes and generated links stable when renaming actions. Update interfaces, implementations, callers and mocks together.

## Verification and handoff

Test success, invalid input, forbidden access and missing resources.
