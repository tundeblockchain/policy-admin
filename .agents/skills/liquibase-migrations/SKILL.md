---
name: liquibase-migrations
description: Create Liquibase migrations.
---

# Create Liquibase migrations

Add unique changesets without editing applied history. Separate expansion, backfill and removal.

Treat SQL referenced by applied changesets as immutable. Test upgrades against a database migrated by the prior revision. When replacing a routine signature, verify execution grants, rollback and calling code together.

## Verification and handoff

Upgrade empty and prior schemas locally. Repeat for idempotence and rehearse recovery.
