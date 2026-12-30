# Service design

- PolicyAdmin.Api hosts controllers, authentication and HTTP response formatting. ASP.NET serialises response models to JSON here.
- PolicyAdmin.Service owns business decisions, permissions and orchestration.
- PolicyAdmin.Repository contains persistence models, Dapper calls and database connection setup. Map named columns directly to models.

Keep each interface in a separate file under Interfaces in its owning project. Place conditional returns on the next indented line. Keep C# files under 150 lines.

## Identity and health contracts

| Route | Success | Failure |
| --- | --- | --- |
| `GET /health/live` | Anonymous 200 when the API can respond | A database outage alone must leave this probe healthy. |
| `GET /health/ready` | Anonymous 200 after a bounded database check confirms the required migration and routine are available | 503 while unavailable. Return no connection or schema details. |
| `GET /api/me` | 200 with the caller's active profile and effective access | 401 for missing or invalid credentials, 403 for missing or disabled local access, 503 if access cannot be resolved due to an outage. |

Example response for a fictional broker fixture

```json
{
  "displayName": "Alex Example",
  "roles": ["Broker"],
  "permissions": ["dashboard.view"],
  "brokerageId": "demo-brokerage-a"
}
```

Return arrays even for a single grant. Internal fixtures have a null brokerage identifier. Never infer unrestricted access from a null identifier. Set `Cache-Control: no-store` for the profile. Use Problem Details for API errors with a stable status, title and trace identifier. Do not include tokens, SQL or exception text. Publish these contracts in OpenAPI alongside implementation.

## Implementation order

1. Scaffold a .NET 10 Web API under `backend/`. Keep HTTP handlers responsible for binding, policy enforcement and response mapping. Keep identity resolution, decisions and subsequent business rules in application services. Inject Firebase and database adapters at startup.
2. Accept Firebase ID tokens in the bearer header. Validate signature, issuer, audience, expiry and subject using a maintained verifier configured for the expected project. Confine emulator trust to explicit local and test profiles. Fail startup if hosted configuration enables emulator trust. Allow only configured frontend origins.
3. Resolve the verified subject to an active local user on each protected request. Fetch named fields through a parameterised Dapper call to the agreed PostgreSQL fetch routine. Use an Npgsql data source, short-lived connections, bounded timeouts and request cancellation. Coordinate the migration and fixture identifiers with the database owner before wiring the endpoint.
4. Require authentication by default except for the probes. Derive permissions and brokerage scope on the server. Reject inconsistent broker mappings. Never accept identity, role or scope overrides from the client. Apply authorization to every protected operation, including direct requests that bypass navigation. Clear profile state on sign-out or account change.
5. Follow the [database conventions](database.md) for future writes. Keep event creation, data changes, archival and audit in one transaction. The profile read creates no business event. User activity logging remains deferred under the [product decisions](../requirements/README.md).

## Evidence required for acceptance

- Use xUnit to exercise missing, expired and wrong-project credentials, unassigned and disabled users, and a broker missing its brokerage. Verify invalid credentials never trigger profile lookup.
- Run the API against migrated disposable PostgreSQL. Check both fixture profiles, remove a grant and verify the next request reflects the change. A database outage must return 503 for readiness and a valid profile request without silently granting access.
- Demonstrate browser sign-in, sign-out and account switching with no stale profile. Check an unassigned user sees an access-denied state. Keep demo grants isolated from production provisioning.

The main unresolved dependency is the default permission matrix and record visibility within a brokerage. Seed only the minimum demonstration access pending owner decisions. If profile mapping fails, deny access and restore the last compatible API and database contract before retrying.
