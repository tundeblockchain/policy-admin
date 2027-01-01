/*
 * Description: Link a new quote to its optional earlier parent and record the supplied expiry.
 * Parameters: QuoteId is new. ParentId identifies its source. Relation and ExpiresAt are service decisions.
 *             ChangedBy identifies the authenticated actor.
 * Amendments:
 *   2027-01-01 Use stable integer Relation codes documented in QuoteHistory.sql.
 *   2027-01-01 PAS-23 / PAS-25 Initial quote history contract.
 */
CREATE PROCEDURE pas."QuoteRevision_u"(
    IN "QuoteId" uuid,
    IN "ParentId" uuid,
    IN "Relation" integer,
    IN "ExpiresAt" timestamptz,
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    source_id ALIAS FOR "QuoteId";
    parent_id ALIAS FOR "ParentId";
    actor ALIAS FOR "ChangedBy";
    event_id bigint;
    record_key text := 'quotation:' || source_id;
BEGIN
    -- Attach metadata only to the quote just saved by this actor. The earlier event prevents cycles.
    SELECT q."EventID" INTO STRICT event_id
      FROM pas."Quotation" q
     WHERE q."QuoteId" = source_id AND q."ChangedBy" = actor
       AND q.xmin = pg_current_xact_id()::xid
       AND (parent_id IS NULL OR EXISTS (
            SELECT FROM pas."Quotation" p
             WHERE p."QuoteId" = parent_id AND p."EventID" < q."EventID"
               AND p."BrokerageId" IS NOT DISTINCT FROM q."BrokerageId"
               AND p."AssignedSubject" = q."AssignedSubject"
       ));

    INSERT INTO pas."QuoteRevision" ("QuoteId", "ParentId", "Relation", "ExpiresAt", "ChangedBy", "DateModified")
    VALUES (source_id, parent_id, "Relation", "ExpiresAt", actor, transaction_timestamp());

    CALL pas."Audit_i"(event_id, record_key, 'ParentId', NULL, parent_id::text);
    CALL pas."Audit_i"(event_id, record_key, 'Relation', NULL, "Relation"::text);
    CALL pas."Audit_i"(event_id, record_key, 'ExpiresAt', NULL, "ExpiresAt"::text);
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."QuoteRevision_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."QuoteRevision_u" TO pas_api;
