---
name: dapper-repositories
description: Write Dapper repositories.
---

# Write Dapper repositories

Bind parameters and map named columns. Share the Npgsql transaction across related writes.

Keep persistence models, repository interfaces and concrete implementations separate. Prefer typed result columns over serialised payloads. Match argument names and types exactly to the database contract. Verify output mapping, empty rows, arrays, nullable values and cancellation against the real provider.

Name methods with a precise action verb and the object it acts on. Use the Async suffix for asynchronous methods. Use `FetchRelationshipsAsync` for a read and `BuildFetchRelationshipsCommand` for a helper that only builds the command. Preserve the stored procedure contract. Update interfaces, implementations, callers and mocks together.

Use stored procedures exclusively for application database calls. Set CommandType.StoredProcedure and bind typed inputs and outputs. Keep cursor reads, cursor closure and transaction locks in PostgreSQL procedures. Never embed SQL strings in application code or move them into shared constants. Use typed composite arrays for multi-row outputs and preserve ordering and empty results.

## Verification and handoff

Verify null mapping, rollback and competing writes on disposable PostgreSQL.
