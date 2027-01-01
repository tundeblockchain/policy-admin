# Formula approval and quotation storage

PAS-64 preserves simulator definitions and adds formula publication attempts with submission-time dates. New foreign keys may briefly block writers to FormulaVersion and Event. Upgrade all product publication writers before enabling formula approvals. Acquire the exclusive application-wide writer lock through LockAccess before fetching the decision state. Write the successor and closure on the same connection in one transaction without intervening savepoints. A closure verifies the source row belongs to the current top-level transaction.

Run [formula publication verification](../../database/verify-formula-publication.sql) on a disposable database. Rollback refuses to remove recorded decisions. Use forward repair or restore a tested backup after writes.
