---
name: postgresql-development
description: Design PostgreSQL schemas and queries.
---

# Design PostgreSQL schemas and queries

Specify keys, constraints and access patterns. Compare query plans on representative synthetic data.

Separate schema definitions from routines. Give each routine a concise description, explicit argument directions and types, a result contract and an amendment history. Keep statements readable with one argument per line for long signatures. Use native typed columns for application reads.

## Verification and handoff

Prove invalid rows fail and report index costs and plan changes.

Expose application reads and locks through named stored procedures. Consume and close cursors inside PostgreSQL. Return typed rows with explicit column names and preserve empty collections. Keep business decisions in the service layer.
