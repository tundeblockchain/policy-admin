/*
 * Description: Record an attempt or archive and replace its current state under one event.
 * Parameters: Id identifies the attempt. QuestionnaireVersionId and RuleVersionId pin its pair.
 *             Revision is NULL on insert or the expected EventID on update.
 *             ActorUid and ActorName identify the verified writer. The service supplies Status,
 *             optional Reason and the optional Checker username with its CheckerUid.
 * Result: No rows. Stale revisions or changed targets raise 40001.
 * Amendments:
 *   2026-12-31  PAS-35  Preserve each questionnaire and rule publication decision.
 */
CREATE PROCEDURE pas."QuestionnairePublication_u"(
    IN "Id" uuid,
    IN "QuestionnaireVersionId" uuid,
    IN "RuleVersionId" uuid,
    IN "Status" text,
    IN "Revision" bigint,
    IN "ActorUid" text,
    IN "ActorName" text,
    IN "Reason" text,
    IN "Checker" text,
    IN "CheckerUid" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    request_id ALIAS FOR "Id";
    form_id ALIAS FOR "QuestionnaireVersionId";
    rule_id ALIAS FOR "RuleVersionId";
    prior pas."QuestionnairePublication";
    event_id bigint;
    record_key text := 'questionnaire-publication:' || request_id;
BEGIN
    IF "Revision" IS NOT NULL THEN
        SELECT a.* INTO prior FROM pas."QuestionnairePublication" a
         WHERE a."Id" = request_id AND a."EventID" = "Revision"
           AND a."QuestionnaireVersionId" = form_id AND a."RuleVersionId" = rule_id
           FOR UPDATE;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Stale questionnaire publication' USING ERRCODE = '40001';
        END IF;
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key || ':' || coalesce("Revision"::text, 'create'), "ActorName",
            'questionnaire.publication.' || "Status")
    RETURNING "EventID" INTO event_id;

    IF "Revision" IS NULL THEN
        INSERT INTO pas."QuestionnairePublication" (
            "Id", "QuestionnaireVersionId", "RuleVersionId", "Status",
            "MakerUid", "Maker", "CheckerUid", "Checker", "Reason", "EventID", "ChangedBy", "DateModified"
        ) VALUES (
            request_id, form_id, rule_id, "Status",
            "ActorUid", "ActorName", "CheckerUid", "Checker", "Reason", event_id, "ActorName", transaction_timestamp()
        );
        CALL pas."Audit_i"(event_id, record_key, 'QuestionnaireVersionId', NULL, form_id::text);
        CALL pas."Audit_i"(event_id, record_key, 'RuleVersionId', NULL, rule_id::text);
        CALL pas."Audit_i"(event_id, record_key, 'MakerUid', NULL, "ActorUid");
        CALL pas."Audit_i"(event_id, record_key, 'Maker', NULL, "ActorName");
    ELSE
        INSERT INTO pas."QuestionnairePublication_A" SELECT prior.*, event_id;
        UPDATE pas."QuestionnairePublication" a
           SET "Status" = "QuestionnairePublication_u"."Status",
               "CheckerUid" = "QuestionnairePublication_u"."CheckerUid",
               "Checker" = "QuestionnairePublication_u"."Checker",
               "Reason" = "QuestionnairePublication_u"."Reason",
               "EventID" = event_id,
               "ChangedBy" = "ActorName",
               "DateModified" = transaction_timestamp()
         WHERE a."Id" = request_id;
    END IF;

    CALL pas."Audit_i"(event_id, record_key, 'ActorUid', NULL, "ActorUid");
    CALL pas."Audit_i"(event_id, record_key, 'Status', prior."Status", "Status");
    CALL pas."Audit_i"(event_id, record_key, 'CheckerUid', prior."CheckerUid", "CheckerUid");
    CALL pas."Audit_i"(event_id, record_key, 'Checker', prior."Checker", "Checker");
    CALL pas."Audit_i"(event_id, record_key, 'Reason', prior."Reason", "Reason");
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."QuestionnairePublication_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."QuestionnairePublication_u" TO pas_api;
