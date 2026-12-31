/*
 * Description: Persist a service decision and any related interval changes under one event.
 * Parameters: Id identifies the request. ProductVersionId and optional RateVersionId bind its
 *             immutable draft. Revision is NULL for insert or the last EventID for replacement.
 *             ActorUid and ActorName identify the writer. Status, Reason, Checker, CheckerUid
 *             and exclusive EffectiveTo are supplied by the service. PreviousIds, PreviousRevisions
 *             and PreviousEnds pair by position to close related intervals, or are empty arrays.
 * Result: No rows. Stale requests raise 40001. Roll back the complete transaction on failure.
 * Amendments:
 *   PAS-33 / PAS-37  Persist linked approval decisions and related interval history.
 */
CREATE PROCEDURE pas."Publication_u"(
    IN "Id" uuid,
    IN "ProductVersionId" uuid,
    IN "RateVersionId" uuid,
    IN "Status" text,
    IN "Revision" bigint,
    IN "ActorUid" text,
    IN "ActorName" text,
    IN "Reason" text,
    IN "Checker" text,
    IN "CheckerUid" text,
    IN "EffectiveTo" date,
    IN "PreviousIds" uuid[],
    IN "PreviousRevisions" bigint[],
    IN "PreviousEnds" date[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    request_id ALIAS FOR "Id";
    product_id ALIAS FOR "ProductVersionId";
    rate_id ALIAS FOR "RateVersionId";
    prior pas."Publication";
    related pas."Publication";
    target record;
    starts date;
    event_id bigint;
    record_key text := 'publication:' || request_id;
BEGIN
    IF "PreviousIds" IS NULL OR cardinality("PreviousIds") IS DISTINCT FROM cardinality("PreviousRevisions")
       OR cardinality("PreviousIds") IS DISTINCT FROM cardinality("PreviousEnds") THEN
        RAISE EXCEPTION 'Inconsistent predecessor arrays' USING ERRCODE = '2202E';
    END IF;

    IF "Revision" IS NULL THEN
        IF rate_id IS NULL THEN
            SELECT p."EffectiveFrom" INTO starts FROM pas."ProductVersion" p
             WHERE p."ProductVersionId" = product_id;
        ELSE
            SELECT r."EffectiveFrom" INTO starts FROM pas."RateVersion" r
             WHERE r."RateVersionId" = rate_id AND r."ProductVersionId" = product_id;
        END IF;
        IF starts IS NULL THEN
            RAISE EXCEPTION 'Missing source version' USING ERRCODE = '23503';
        END IF;
    ELSE
        SELECT a.* INTO prior FROM pas."Publication" a
         WHERE a."Id" = request_id AND a."EventID" = "Revision"
           AND a."ProductVersionId" = product_id AND a."RateVersionId" IS NOT DISTINCT FROM rate_id
           FOR UPDATE;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Stale publication' USING ERRCODE = '40001';
        END IF;
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key || ':' || coalesce("Revision"::text, 'create'), "ActorName", 'publication.' || "Status")
    RETURNING "EventID" INTO event_id;

    IF "Revision" IS NULL THEN
        INSERT INTO pas."Publication" (
            "Id", "ProductVersionId", "RateVersionId", "EffectiveFrom", "EffectiveTo", "Status",
            "MakerUid", "Maker", "CheckerUid", "Checker", "Reason", "SubmittedEventID",
            "EventID", "ChangedBy", "DateModified"
        ) VALUES (
            request_id, product_id, rate_id, starts, "EffectiveTo", "Status",
            "ActorUid", "ActorName", "CheckerUid", "Checker", "Reason", event_id,
            event_id, "ActorName", transaction_timestamp()
        );
        CALL pas."Audit_i"(event_id, record_key, 'ProductVersionId', NULL, product_id::text);
        CALL pas."Audit_i"(event_id, record_key, 'RateVersionId', NULL, rate_id::text);
        CALL pas."Audit_i"(event_id, record_key, 'EffectiveFrom', NULL, starts::text);
        CALL pas."Audit_i"(event_id, record_key, 'MakerUid', NULL, "ActorUid");
        CALL pas."Audit_i"(event_id, record_key, 'Maker', NULL, "ActorName");
    ELSE
        INSERT INTO pas."Publication_A" SELECT prior.*, event_id;
        UPDATE pas."Publication" a
           SET "Status" = "Publication_u"."Status",
               "EffectiveTo" = "Publication_u"."EffectiveTo",
               "CheckerUid" = "Publication_u"."CheckerUid",
               "Checker" = "Publication_u"."Checker",
               "Reason" = "Publication_u"."Reason",
               "EventID" = event_id,
               "ChangedBy" = "ActorName",
               "DateModified" = transaction_timestamp()
         WHERE a."Id" = request_id;
    END IF;

    CALL pas."Audit_i"(event_id, record_key, 'ActorUid', NULL, "ActorUid");
    CALL pas."Audit_i"(event_id, record_key, 'Status', prior."Status", "Status");
    CALL pas."Audit_i"(event_id, record_key, 'EffectiveTo', prior."EffectiveTo"::text, "EffectiveTo"::text);
    CALL pas."Audit_i"(event_id, record_key, 'CheckerUid', prior."CheckerUid", "CheckerUid");
    CALL pas."Audit_i"(event_id, record_key, 'Checker', prior."Checker", "Checker");
    CALL pas."Audit_i"(event_id, record_key, 'Reason', prior."Reason", "Reason");

    FOR target IN
        SELECT * FROM unnest("PreviousIds", "PreviousRevisions", "PreviousEnds") AS t(id, revision, ends)
         ORDER BY t.id
    LOOP
        SELECT a.* INTO related FROM pas."Publication" a
         WHERE a."Id" = target.id AND a."EventID" = target.revision AND a."Id" <> request_id
           FOR UPDATE;
        IF NOT FOUND OR target.ends IS NULL THEN
            RAISE EXCEPTION 'Stale predecessor' USING ERRCODE = '40001';
        END IF;
        INSERT INTO pas."Publication_A" SELECT related.*, event_id;
        UPDATE pas."Publication" a
           SET "EffectiveTo" = target.ends,
               "EventID" = event_id,
               "ChangedBy" = "ActorName",
               "DateModified" = transaction_timestamp()
         WHERE a."Id" = target.id;
        CALL pas."Audit_i"(event_id, 'publication:' || target.id, 'EffectiveTo',
                          related."EffectiveTo"::text, target.ends::text);
    END LOOP;
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."Publication_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Publication_u" TO pas_api;
