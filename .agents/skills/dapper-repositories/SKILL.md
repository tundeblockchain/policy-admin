---
name: dapper-repositories
description: Write Dapper repositories.
---

# Write Dapper repositories

Bind parameters and map named columns. Share the Npgsql transaction across related writes.

Keep persistence models, repository interfaces and concrete implementations separate. Prefer typed result columns over serialised payloads. Match argument names and types exactly to the database contract. Verify output mapping, empty rows, arrays, nullable values and cancellation against the real provider.

## Verification and handoff

Verify null mapping, rollback and competing writes on disposable PostgreSQL.
