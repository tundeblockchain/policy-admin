/*
 * Description: Insert an approval or archive and replace its mutable fields atomically.
 * Parameters: request_id identifies this event. approval_id identifies the request.
 *             expected is NULL for creation or the exact current EventID for an update.
 *             actor_uid identifies the original maker on creation. actor_name attributes this write.
 *             action_name names the immutable transaction. details and assessed_amount are its contents.
 *             new_status and decision_reason describe this action. Both checker fields may be NULL.
 * Result: No result set. A stale or missing revision raises P0002.
 * Amendments:
 *   PAS-27  Initial approval persistence.
 *   PAS-62  Preserve maker identity on resubmission and archive decision reasons and amendments.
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
    IN new_status      text,
    IN decision_reason text,
    IN checker_uid     text,
    IN checker_name    text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    previous pas."Approval";
    record_key text := 'approval:' || approval_id;
BEGIN
    IF expected IS NOT NULL THEN
        SELECT * INTO previous
          FROM pas."Approval"
         WHERE "Id" = approval_id AND "EventID" = expected
           FOR UPDATE;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Stale revision' USING ERRCODE = 'P0002';
        END IF;
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor_name, 'approval.' || new_status)
    RETURNING "EventID" INTO event_id;

    IF expected IS NULL THEN
        INSERT INTO pas."Approval" (
            "Id", "Transaction", "Description", "Amount", "Status", "Reason",
            "MakerUid", "Maker", "CheckerUid", "Checker", "EventID", "ChangedBy", "DateModified"
        ) VALUES (
            approval_id, action_name, details, assessed_amount, new_status, decision_reason,
            actor_uid, actor_name, checker_uid, checker_name, event_id, actor_name, transaction_timestamp()
        );
        CALL pas."Audit_i"(event_id, record_key, 'MakerUid', NULL, actor_uid);
        CALL pas."Audit_i"(event_id, record_key, 'Maker', NULL, actor_name);
        CALL pas."Audit_i"(event_id, record_key, 'Transaction', NULL, action_name);
    ELSE
        INSERT INTO pas."Approval_A" (
            "Id", "Transaction", "Description", "Amount", "Status", "Reason",
            "MakerUid", "Maker", "CheckerUid", "Checker", "EventID", "ChangedBy", "DateModified", "ReplacedBy"
        ) VALUES (
            previous."Id", previous."Transaction", previous."Description", previous."Amount",
            previous."Status", previous."Reason", previous."MakerUid", previous."Maker",
            previous."CheckerUid", previous."Checker", previous."EventID", previous."ChangedBy",
            previous."DateModified", event_id
        );

        UPDATE pas."Approval"
           SET "Description" = details,
               "Amount" = assessed_amount,
               "CheckerUid" = checker_uid,
               "Checker" = checker_name,
               "Status" = new_status,
               "Reason" = decision_reason,
               "EventID" = event_id,
               "ChangedBy" = actor_name,
               "DateModified" = transaction_timestamp()
         WHERE "Id" = approval_id;
    END IF;

    CALL pas."Audit_i"(event_id, record_key, 'Description', previous."Description", details);
    CALL pas."Audit_i"(event_id, record_key, 'Amount', previous."Amount"::text, assessed_amount::text);
    CALL pas."Audit_i"(event_id, record_key, 'CheckerUid', previous."CheckerUid", checker_uid);
    CALL pas."Audit_i"(event_id, record_key, 'Checker', previous."Checker", checker_name);
    CALL pas."Audit_i"(event_id, record_key, 'Status', previous."Status", new_status);

    -- Audit_i omits equal values. Each decision must retain its own reason even when repeated.
    IF expected IS NOT NULL OR decision_reason IS NOT NULL THEN
        INSERT INTO pas."Audit" ("EventID", "UID", "Field", "Before", "After", "ChangedBy", "DateModified")
        VALUES (event_id, record_key, 'Reason', previous."Reason", decision_reason, actor_name, transaction_timestamp());
    END IF;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."Approval_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Approval_u" TO pas_api;
