/*
 * Description: Append one complete disclosure snapshot, including the service's assessment on submission.
 * Parameters: QuoteId identifies the draft. ExpectedRevision is zero before the first save. SubmissionId
 *             is null for an unsubmitted draft. Lives contains separate answers and optional assessment
 *             evidence for each life. ChangedBy identifies the authenticated actor. No output.
 * Amendments:
 *   2027-01-01 PAS-29 / PAS-32 Initial immutable saves. Keep answers and reasons out of audit metadata.
 */
CREATE PROCEDURE pas."ApplicationRevision_u"(
    IN "QuoteId" uuid,
    IN "ExpectedRevision" integer,
    IN "SubmissionId" uuid,
    IN "Lives" pas.application_life[],
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    source_id ALIAS FOR "QuoteId";
    actor ALIAS FOR "ChangedBy";
    form_id uuid;
    prior integer;
    revision_no integer;
    event_id bigint;
    record_key text := 'application:' || source_id;
BEGIN
    -- Lock before reading the high-water mark. The service holds the access lock in READ COMMITTED.
    SELECT d."QuestionnaireVersionId" INTO STRICT form_id
      FROM pas."ApplicationDraft" d
     WHERE d."QuoteId" = source_id
       FOR UPDATE;
    SELECT coalesce(max(r."Revision"), 0) INTO prior
      FROM pas."ApplicationRevision" r
     WHERE r."QuoteId" = source_id;
    IF prior IS DISTINCT FROM "ExpectedRevision" THEN
        RAISE EXCEPTION 'Stale application revision' USING ERRCODE = '40001';
    END IF;
    revision_no := prior + 1;

    IF coalesce(cardinality("Lives"), 0) = 0 OR EXISTS (
        SELECT FROM unnest("Lives") l
         WHERE l."Answers" IS NULL OR l."Matches" IS NULL
            OR ("SubmissionId" IS NULL) <> (l."RuleVersionId" IS NULL)
    ) THEN
        RAISE EXCEPTION 'Incomplete application snapshot' USING ERRCODE = '23514';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key || ':revision:' || revision_no, actor, 'application.revision')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."ApplicationRevision" (
        "QuoteId", "Revision", "SubmissionId", "EventID", "ChangedBy", "DateModified"
    ) VALUES (source_id, revision_no, "SubmissionId", event_id, actor, transaction_timestamp());

    INSERT INTO pas."ApplicationLife" (
        "QuoteId", "Revision", "Life", "Declaration", "Consent", "QuestionnaireVersionId", "RuleVersionId",
        "Outcome", "Disposition", "ChangedBy", "DateModified"
    )
    SELECT source_id, revision_no, l."Life", l."Declaration", l."Consent", form_id, l."RuleVersionId",
           l."Outcome", l."Disposition", actor, transaction_timestamp()
      FROM unnest("Lives") l;

    INSERT INTO pas."ApplicationAnswer" (
        "QuoteId", "Revision", "Life", "QuestionnaireVersionId", "FieldCode", "Occurrence", "Values",
        "ChangedBy", "DateModified"
    )
    SELECT source_id, revision_no, l."Life", form_id, a."FieldCode", a."Occurrence", a."Values",
           actor, transaction_timestamp()
      FROM unnest("Lives") l CROSS JOIN LATERAL unnest(l."Answers") a;

    INSERT INTO pas."ApplicationMatch" (
        "QuoteId", "Revision", "Life", "RuleVersionId", "Code", "Position", "Outcome", "Reason",
        "ChangedBy", "DateModified"
    )
    SELECT source_id, revision_no, l."Life", l."RuleVersionId", m."Code", m.ordinality, m."Outcome", m."Reason",
           actor, transaction_timestamp()
      FROM unnest("Lives") l CROSS JOIN LATERAL unnest(l."Matches") WITH ORDINALITY m;

    CALL pas."Audit_i"(event_id, record_key, 'Revision', prior::text, revision_no::text);
    CALL pas."Audit_i"(event_id, record_key, 'SubmissionId', NULL, "SubmissionId"::text);
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."ApplicationRevision_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ApplicationRevision_u" TO pas_api;
