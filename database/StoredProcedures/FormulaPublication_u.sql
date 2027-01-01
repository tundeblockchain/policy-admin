/*
 * Description: Persist one formula attempt, decision or related interval closure.
 * Parameters: Id binds FormulaVersionId and the submitted EffectiveFrom and exclusive EffectiveTo.
 *             Revision is NULL to insert or the last EventID to replace. ActorUid and ActorName
 *             identify the writer. Status, Reason, CheckerUid and Checker describe a decision.
 *             For closure only, set ProductClosureId to the old product request or FormulaSuccessorId
 *             to the new formula request. The service supplies the new end. Preserve prior decisions.
 * Result: EventID identifies the atomic write. Roll back the transaction on conflict (40001).
 * Amendments:
 *   2026-12-31 PAS-64 Archive attempts and share closure events with the related publication.
 */
CREATE PROCEDURE pas."FormulaPublication_u"(
    IN "Id" uuid,
    IN "FormulaVersionId" uuid,
    IN "EffectiveFrom" date,
    IN "EffectiveTo" date,
    IN "Status" text,
    IN "ActorUid" text,
    IN "ActorName" text,
    IN "Reason" text,
    IN "CheckerUid" text,
    IN "Checker" text,
    IN "Revision" bigint,
    IN "ProductClosureId" uuid,
    IN "FormulaSuccessorId" uuid,
    OUT "EventID" bigint
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    request_id ALIAS FOR "Id";
    formula_id ALIAS FOR "FormulaVersionId";
    event_id ALIAS FOR "EventID";
    prior pas."FormulaPublication";
    record_key text := 'formula-publication:' || request_id;
    closing boolean := "ProductClosureId" IS NOT NULL OR "FormulaSuccessorId" IS NOT NULL;
BEGIN
    IF "Revision" IS NOT NULL THEN
        SELECT a.* INTO prior FROM pas."FormulaPublication" a
         WHERE a."Id" = request_id AND a."EventID" = "Revision"
           AND a."FormulaVersionId" = formula_id AND a."EffectiveFrom" = "FormulaPublication_u"."EffectiveFrom"
           FOR UPDATE;
        IF NOT FOUND OR (NOT closing AND prior."EffectiveTo" IS DISTINCT FROM "EffectiveTo") THEN
            RAISE EXCEPTION 'Stale formula publication' USING ERRCODE = '40001';
        END IF;
    END IF;

    IF closing THEN
        IF "Revision" IS NULL OR prior."EffectiveTo" IS NOT NULL OR "EffectiveTo" IS NULL
            OR ("ProductClosureId" IS NOT NULL AND "FormulaSuccessorId" IS NOT NULL) THEN
            RAISE EXCEPTION 'Invalid closure target' USING ERRCODE = '40001';
        END IF;

        -- Only the transaction that wrote the matching source may attach its event to a closure.
        IF "ProductClosureId" IS NOT NULL THEN
            SELECT p."EventID" INTO event_id
              FROM pas."Publication" p JOIN pas."FormulaVersion" f USING ("ProductVersionId")
             WHERE p."Id" = "ProductClosureId" AND p."RateVersionId" IS NULL AND f."FormulaVersionId" = formula_id
               AND p."EffectiveTo" = "FormulaPublication_u"."EffectiveTo" AND p."ChangedBy" = "ActorName"
               AND p.xmin = pg_current_xact_id()::xid
             FOR UPDATE OF p;
        ELSE
            SELECT a."EventID" INTO event_id
              FROM pas."FormulaPublication" a JOIN pas."FormulaVersion" f USING ("FormulaVersionId")
              JOIN pas."FormulaVersion" old_f USING ("ProductVersionId")
             WHERE a."Id" = "FormulaSuccessorId" AND a."Id" <> request_id AND old_f."FormulaVersionId" = formula_id
               AND a."EffectiveFrom" = "FormulaPublication_u"."EffectiveTo" AND a."ChangedBy" = "ActorName"
               AND a.xmin = pg_current_xact_id()::xid
             FOR UPDATE OF a;
        END IF;
        IF event_id IS NULL THEN
            RAISE EXCEPTION 'Unrelated publication event' USING ERRCODE = '40001';
        END IF;
        "Status" := prior."Status";
        "Reason" := prior."Reason";
        "CheckerUid" := prior."CheckerUid";
        "Checker" := prior."Checker";
    ELSE
        INSERT INTO pas."Event" AS e ("RequestID", "Actor", "Operation")
        VALUES (record_key || ':' || coalesce("Revision"::text, 'create'), "ActorName", 'formula.publication.' || "Status")
        RETURNING e."EventID" INTO event_id;
    END IF;

    IF "Revision" IS NULL THEN
        INSERT INTO pas."FormulaPublication" (
            "Id", "FormulaVersionId", "EffectiveFrom", "EffectiveTo", "Status", "MakerUid", "Maker", "CheckerUid",
            "Checker", "Reason", "SubmittedEventID", "EventID", "ChangedBy", "DateModified"
        ) VALUES (
            request_id, formula_id, "EffectiveFrom", "EffectiveTo", "Status", "ActorUid", "ActorName", "CheckerUid",
            "Checker", "Reason", event_id, event_id, "ActorName", transaction_timestamp()
        );
        CALL pas."Audit_i"(event_id, record_key, 'FormulaVersionId', NULL, formula_id::text);
        CALL pas."Audit_i"(event_id, record_key, 'EffectiveFrom', NULL, "EffectiveFrom"::text);
        CALL pas."Audit_i"(event_id, record_key, 'MakerUid', NULL, "ActorUid");
        CALL pas."Audit_i"(event_id, record_key, 'Maker', NULL, "ActorName");
    ELSE
        INSERT INTO pas."FormulaPublication_A" SELECT prior.*, event_id;
        UPDATE pas."FormulaPublication" a
           SET "Status" = "FormulaPublication_u"."Status",
               "EffectiveTo" = "FormulaPublication_u"."EffectiveTo",
               "CheckerUid" = "FormulaPublication_u"."CheckerUid",
               "Checker" = "FormulaPublication_u"."Checker",
               "Reason" = "FormulaPublication_u"."Reason",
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
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."FormulaPublication_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."FormulaPublication_u" TO pas_api;
