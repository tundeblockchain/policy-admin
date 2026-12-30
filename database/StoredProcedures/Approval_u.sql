/*
 * Description: Insert a request or update its decision using the expected event revision.
 *              Preserve the prior row and attribute field changes to the supplied username.
 * Amendments:
 *   PAS-27  Initial approval persistence.
 */
CREATE PROCEDURE pas."Approval_u"(
    IN request_id      text,
    IN approval_id     uuid,
    IN expected        bigint,
    IN actor_uid       text,
    IN actor_name      text,
    IN action_name     text,
    IN details         text,
    IN assessed_amount numeric,
    IN new_status      text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    previous pas."Approval";
    record_key text := 'approval:' || approval_id;
BEGIN
    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor_name, 'approval.' || new_status)
    RETURNING "EventID" INTO event_id;

    IF expected IS NULL THEN
        INSERT INTO pas."Approval" (
            "Id", "Transaction", "Description", "Amount", "Status",
            "MakerUid", "Maker", "EventID", "ChangedBy", "DateModified"
        ) VALUES (
            approval_id, action_name, details, assessed_amount, new_status,
            actor_uid, actor_name, event_id, actor_name, transaction_timestamp()
        );
        CALL pas."Audit_i"(event_id, record_key, 'MakerUid', NULL, actor_uid);
        CALL pas."Audit_i"(event_id, record_key, 'Maker', NULL, actor_name);
        CALL pas."Audit_i"(event_id, record_key, 'Transaction', NULL, action_name);
        CALL pas."Audit_i"(event_id, record_key, 'Description', NULL, details);
        CALL pas."Audit_i"(event_id, record_key, 'Amount', NULL, assessed_amount::text);
    ELSE
        SELECT * INTO previous
          FROM pas."Approval"
         WHERE "Id" = approval_id AND "EventID" = expected
           FOR UPDATE;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Stale revision' USING ERRCODE = 'P0002';
        END IF;

        INSERT INTO pas."Approval_A" SELECT previous.*, event_id;
        UPDATE pas."Approval"
           SET "CheckerUid" = actor_uid,
               "Checker" = actor_name,
               "Status" = new_status,
               "EventID" = event_id,
               "ChangedBy" = actor_name,
               "DateModified" = transaction_timestamp()
         WHERE "Id" = approval_id;
        CALL pas."Audit_i"(event_id, record_key, 'CheckerUid', previous."CheckerUid", actor_uid);
        CALL pas."Audit_i"(event_id, record_key, 'Checker', previous."Checker", actor_name);
    END IF;

    CALL pas."Audit_i"(event_id, record_key, 'Status', previous."Status", new_status);
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."Approval_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Approval_u" TO pas_api;
