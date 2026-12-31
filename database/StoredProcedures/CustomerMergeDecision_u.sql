/*
 * Description: Record a service-authorised decision and persist an approved selection atomically.
 *              request_id identifies this command, actor and subject the checker username and UID,
 *              proposal_id and expected_revision the proposal version, decision and reason the outcome.
 * Amendments:
 *   PAS-30  Archive the pending version and share one event with all changed rows.
 */
CREATE PROCEDURE pas."CustomerMergeDecision_u"(
    IN request_id text,
    IN actor text,
    IN subject text,
    IN proposal_id bigint,
    IN expected_revision bigint,
    IN decision text,
    IN reason text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    e bigint;
    prior pas."CustomerMerge";
    key text := 'merge:' || proposal_id;
BEGIN
    SELECT * INTO STRICT prior FROM pas."CustomerMerge"
     WHERE "Id" = proposal_id AND "Revision" = expected_revision
       AND "Status" = 'Pending'
       FOR UPDATE;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor, 'customer.merge.decision') RETURNING "EventID" INTO e;

    INSERT INTO pas."CustomerMerge_A" SELECT prior.*, e;
    UPDATE pas."CustomerMerge"
       SET "Status" = decision, "Checker" = subject, "Reason" = reason,
           "Revision" = e, "ChangedBy" = actor, "DateModified" = transaction_timestamp()
     WHERE "Id" = proposal_id;

    CALL pas."Audit_i"(e, key, 'Status', prior."Status", decision);
    CALL pas."Audit_i"(e, key, 'Checker', prior."Checker", subject);
    CALL pas."Audit_i"(e, key, 'Reason', prior."Reason", reason);

    IF decision = 'Approved' THEN
        CALL pas."CustomerMergeDetails_u"(e, actor, prior."Survivor", prior."Duplicate", prior."DuplicateFields");
        CALL pas."CustomerMergeLinks_u"(e, actor, prior."Survivor", prior."Duplicate", prior."DuplicateFields");
    END IF;
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerMergeDecision_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerMergeDecision_u" TO pas_api;
