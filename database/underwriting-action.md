# Underwriting action history

PAS-34 and PAS-36 add four empty append-only tables, three composite types and three
procedures. Existing drafts and submissions need no backfill. Apply the migration
before restarting the API with the new composite mappings. Plan for brief write
locks on ApplicationRevision, ApplicationLife and Event during foreign key creation.

The service must verify access to the quote, both customers and the requested
action. Only release permitted fields. Fetching all actions exposes restricted
reasons, actor identities, premiums and loadings to the service.

- UnderwritingAction_f returns newest first, including superseded submissions.
  Loadings and terms are ordered by their original position. Each inserted row
  adds one primary key index entry to its table. History read cost grows with
  the quote's actions. History only returns attachment metadata.
- EvidenceContent_f retrieves the bytes for an exact quote and attachment revision.
  Verify current evidence permissions before each download. The storage ceiling is
  5 MiB per attachment. Include the extra binary data in backup sizing and keep
  evidence, terms, filenames and reasons out of logs. Attachments are immutable.
- UnderwritingAction_u expects the latest action revision across that quote
  (zero for a first insert). Hold the access lock in READ COMMITTED. The routine
  locks the same draft as ApplicationRevision_u, rejects a stale submission or
  revision with SQLSTATE 40001, and assigns the next action revision. Reload
  and recheck permissions and outstanding work before retrying.
- ActorUid identifies the authenticated subject. ChangedBy records the username
  at the time of the action. The event and audit omit sensitive reasons and
  amounts. RelatedRevision links an earlier action on the same quote, including
  across submissions when the service explicitly carries over a request.
  AssigneeUid records the new owner separately from the user who reassigned the case.

Run [application checks](verify-application.sql) on disposable data, with
[underwriting checks](verify-underwriting.sql) in the same directory. Use
rollback-count only before the first action. Rollback refuses to drop history.
After writes, repair forward or restore a verified backup.
