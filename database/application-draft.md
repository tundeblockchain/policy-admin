# Application draft headers

See [underwriting history](underwriting-action.md) for actions taken after submission.

PAS-29 adds immutable draft headers without changing or backfilling existing quotation handoffs.
Apply the migration before opening applications. Foreign key creation can briefly block writes
to Quotation, QuoteAction, QuestionnaireVersion and Event.

The service acquires the exclusive access lock before checking the converted quote, both
customers and current permissions. Fetch the draft by QuoteId under the same transaction.
Only an absent draft requires selecting a published questionnaire and calculating the expiry.
The primary key and unique application reference each add one index entry per draft.
ApplicationDraft_u checks that the handoff belongs to the same quote and the questionnaire
belongs to the quoted product. Pin rules separately on submission. The service must filter the
existing publication catalogue by product and publication status before use.

Run [quotation and draft checks](verify-quotation.sql) on a disposable installation.
Rollback locks the draft table and refuses to discard a populated header.
After writes, repair forward or restore a verified database backup.

## Disclosure and assessment history

PAS-29 and PAS-32 add empty revision, life, answer and match tables. No rows are backfilled.
Allow a short write pause on referenced tables while Liquibase adds foreign keys.
Under READ COMMITTED, ApplicationRevision_u locks the header before checking the latest
revision. A stale save raises SQLSTATE 40001. Reload before attempting another edit.
Each successful save retains the complete snapshot. Only submissions carry rule references
and ordered matches. Audit metadata includes identifiers and revisions only.

ApplicationRevision_f reads the full history of one quote. Cost grows with its saved
answers and matches. Do not use it for listing applications or expose its raw result.
Run [application checks](verify-application.sql) on disposable data. Rollback of the
revision migration requires empty history and takes an exclusive lock. After a save,
repair forward or restore a verified backup.
