/*
 * Description: Append the immutable header and its creation audit in the caller's transaction.
 * Parameters: QuoteId and ApplicationReference must identify the same handoff. QuestionnaireVersionId
 *             identifies the service-selected form for the quoted product. The service supplies the
 *             original ExpiresAt instant and authenticated ChangedBy username.
 * Amendments:
 *   2027-01-01 PAS-29 Initial draft creation. Submission will select the rule version separately.
 */
CREATE PROCEDURE pas."ApplicationDraft_u"(
    IN "QuoteId" uuid,
    IN "ApplicationReference" text,
    IN "QuestionnaireVersionId" uuid,
    IN "ExpiresAt" timestamptz,
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    source_id ALIAS FOR "QuoteId";
    handoff ALIAS FOR "ApplicationReference";
    form_id ALIAS FOR "QuestionnaireVersionId";
    event_id bigint;
    record_key text := 'application:' || source_id;
BEGIN
    -- Check the links without adding composite indexes on the existing quotation and questionnaire tables.
    IF NOT EXISTS (
        SELECT FROM pas."QuoteAction" a
          JOIN pas."Quotation" q ON q."QuoteId" = a."QuoteId"
          JOIN pas."QuestionnaireVersion" v ON v."ProductVersionId" = q."ProductVersionId"
         WHERE a."QuoteId" = source_id AND a."ApplicationReference" = handoff
           AND v."QuestionnaireVersionId" = form_id
    ) THEN
        RAISE EXCEPTION 'Inconsistent application references' USING ERRCODE = '23503';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key || ':draft', "ChangedBy", 'application.draft')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."ApplicationDraft" (
        "QuoteId", "ApplicationReference", "QuestionnaireVersionId", "ExpiresAt", "EventID", "ChangedBy", "DateModified"
    ) VALUES (source_id, handoff, form_id, "ExpiresAt", event_id, "ChangedBy", transaction_timestamp());

    CALL pas."Audit_i"(event_id, record_key, 'ApplicationReference', NULL, handoff);
    CALL pas."Audit_i"(event_id, record_key, 'QuestionnaireVersionId', NULL, form_id::text);
    CALL pas."Audit_i"(event_id, record_key, 'ExpiresAt', NULL, "ExpiresAt"::text);
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."ApplicationDraft_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ApplicationDraft_u" TO pas_api;
