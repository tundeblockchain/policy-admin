/*
 * Description: Append a changed field to the audit trail of an existing event.
 * Amendments:
 *   PAS-24  Define the native PostgreSQL contract.
 *   Add the date, work item and reason for each future change.
 */
CREATE OR REPLACE PROCEDURE pas."Audit_i"(
    e                   bigint,
    uid                 text,
    field_name          text,
    old_value           text,
    new_value           text
)
LANGUAGE sql
AS $$
    INSERT INTO pas."Audit" (
        "EventID", "UID", "Field", "Before", "After", "ChangedBy", "DateModified"
    )
    SELECT e, uid, field_name, old_value, new_value, ev."ChangedBy", ev."DateModified"
      FROM pas."Event" ev
     WHERE ev."EventID" = e
       AND old_value IS DISTINCT FROM new_value;
$$;
