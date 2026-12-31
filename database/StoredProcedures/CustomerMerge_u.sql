/*
 * Description: Record the proposal validated in the service. request_id identifies the command.
 *              actor is the username and subject is the maker UID. Survivor and duplicate
 *              identify exact records and their revisions. selected_fields lists choices,
 *              duplicate_fields names the values to copy from the duplicate.
 * Amendments:
 *   PAS-30  Create the immutable selection and initial status.
 */
CREATE PROCEDURE pas."CustomerMerge_u"(
    IN request_id text,
    IN actor text,
    IN subject text,
    IN survivor text,
    IN duplicate text,
    IN survivor_revision bigint,
    IN duplicate_revision bigint,
    IN selected_fields text[],
    IN duplicate_fields text[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    e bigint;
    key text;
BEGIN
    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor, 'customer.merge.propose') RETURNING "EventID" INTO e;

    INSERT INTO pas."CustomerMerge" (
        "Id", "Survivor", "Duplicate", "SurvivorRevision", "DuplicateRevision",
        "SelectedFields", "DuplicateFields", "Maker", "MakerName", "Revision", "Status",
        "ChangedBy", "DateModified"
    ) VALUES (
        e, survivor, duplicate, survivor_revision, duplicate_revision,
        selected_fields, duplicate_fields, subject, actor, e, 'Pending', actor, transaction_timestamp()
    );

    key := 'merge:' || e;
    CALL pas."Audit_i"(e, key, 'Survivor', NULL, survivor);
    CALL pas."Audit_i"(e, key, 'Duplicate', NULL, duplicate);
    CALL pas."Audit_i"(e, key, 'SelectedFields', NULL, selected_fields::text);
    CALL pas."Audit_i"(e, key, 'DuplicateFields', NULL, duplicate_fields::text);
    CALL pas."Audit_i"(e, key, 'Status', NULL, 'Pending');
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerMerge_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerMerge_u" TO pas_api;
