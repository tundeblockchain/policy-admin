# Formula approval and quotation storage

PAS-64 preserves simulator definitions and adds formula publication attempts with submission-time dates. New foreign keys may briefly block writers to FormulaVersion and Event. Upgrade all product publication writers before enabling formula approvals. Acquire the exclusive application-wide writer lock through LockAccess before fetching the decision state. Write the successor and closure on the same connection in one transaction without intervening savepoints. A closure verifies the source row belongs to the current top-level transaction.

Run [formula publication verification](../../database/verify-formula-publication.sql) on a disposable database. Rollback refuses to remove recorded decisions. Use forward repair or restore a tested backup after writes.

## PAS-22 quotations

Save ordered band limits alongside the new product in one transaction. Legacy products with multiple bands require a new configured version before pricing. Each quotation stores the three version keys, scoped customer references, pricing inputs and matched benefit rows. Use [quotation verification](../../database/verify-quotation.sql) only on a disposable installation. Rollback refuses to drop saved quotes or band settings.