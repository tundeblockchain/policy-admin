/*
 * Description: Append an action to the exact saved quotation, including any application handoff.
 * Parameters: QuoteId identifies the revision. Action is service supplied. ApplicationReference is optional.
 *             ActionName is the enum label for the event log. ChangedBy identifies the authenticated actor.
 * Amendments:
 *   2027-01-01 Use stable integer Action codes documented in QuoteHistory.sql.
 *   2027-01-01 PAS-23 / PAS-25 Initial quote history contract.
 */
CREATE PROCEDURE pas."QuoteAction_u"(
    IN "QuoteId" uuid,
    IN "Action" integer,
    IN "ActionName" text,
    IN "ApplicationReference" text,
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    record_key text := 'quotation:' || "QuoteId";
BEGIN
    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key || ':' || "Action", "ChangedBy", 'quotation.' || "ActionName")
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."QuoteAction" ("QuoteId", "Action", "ApplicationReference", "EventID", "ChangedBy", "DateModified")
    VALUES ("QuoteId", "Action", "ApplicationReference", event_id, "ChangedBy", transaction_timestamp());

    CALL pas."Audit_i"(event_id, record_key, 'Action', NULL, "Action"::text);
    CALL pas."Audit_i"(event_id, record_key, 'ApplicationReference', NULL, "ApplicationReference");
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."QuoteAction_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."QuoteAction_u" TO pas_api;
