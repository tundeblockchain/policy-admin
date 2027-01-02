/*
 * Description: Append an immutable action and its children, event and audit in one transaction.
 * Parameters: QuoteId identifies the authorised application. ExpectedRevision is the last action
 *             number for this quote, initially zero. Action contains the current submission, actor
 *             identity, typed values, ordered loadings, terms and optional attachment.
 *             Attachments require a name, media type and bytes. Revision and DateModified are assigned
 *             here. No output. A stale write raises SQLSTATE 40001.
 * Amendments:
 *   2027-01-02 PAS-34 / PAS-36 Initial recording of evidence, reviews and offers.
 *   2027-01-02 PAS-34 / PAS-36 Add reassignment, attachments, terms and offer renewal.
 */
CREATE PROCEDURE pas."UnderwritingAction_u"(
    IN "QuoteId" uuid,
    IN "ExpectedRevision" integer,
    IN "Action" pas.underwriting_action
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    source_id ALIAS FOR "QuoteId";
    item ALIAS FOR "Action";
    latest_submission uuid;
    application_no integer;
    prior integer;
    revision_no integer;
    event_id bigint;
    record_key text := 'underwriting:' || source_id;
    attachment_kind CONSTANT integer := 12;
BEGIN
    -- Serialise against ApplicationRevision_u, including an amendment saved but not yet submitted.
    PERFORM 1 FROM pas."ApplicationDraft" d WHERE d."QuoteId" = source_id FOR UPDATE;
    SELECT r."Revision", r."SubmissionId" INTO application_no, latest_submission
      FROM pas."ApplicationRevision" r
     WHERE r."QuoteId" = source_id
     ORDER BY r."Revision" DESC LIMIT 1;
    SELECT coalesce(max(a."Revision"), 0) INTO prior
      FROM pas."UnderwritingAction" a
     WHERE a."QuoteId" = source_id;
    IF latest_submission IS NULL OR latest_submission IS DISTINCT FROM item."SubmissionId"
       OR prior IS DISTINCT FROM "ExpectedRevision" THEN
        RAISE EXCEPTION 'Stale underwriting revision' USING ERRCODE = '40001';
    END IF;
    revision_no := prior + 1;

    IF item."Loadings" IS NULL OR EXISTS (
        SELECT FROM unnest(item."Loadings") l
         WHERE NOT EXISTS (
             SELECT FROM pas."ApplicationLife" s
              WHERE (s."QuoteId", s."Revision", s."Life") = (source_id, application_no, l."Life")
         )
    ) THEN
        RAISE EXCEPTION 'Invalid loading collection' USING ERRCODE = '23514';
    END IF;

    IF item."Terms" IS NULL OR EXISTS (
        SELECT FROM unnest(item."Terms") t
         WHERE NOT EXISTS (
             SELECT FROM pas."ApplicationLife" s
              WHERE (s."QuoteId", s."Revision", s."Life") = (source_id, application_no, t."Life")
         )
    ) THEN
        RAISE EXCEPTION 'Invalid term collection' USING ERRCODE = '23514';
    END IF;

    IF item."Kind" <> attachment_kind AND
        (item."FileName" IS NOT NULL OR item."MediaType" IS NOT NULL OR item."Content" IS NOT NULL) THEN
        RAISE EXCEPTION 'Unexpected attachment data' USING ERRCODE = '23514';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key || ':revision:' || revision_no, item."ChangedBy", 'underwriting.action')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."UnderwritingAction" (
        "QuoteId", "Revision", "SubmissionId", "ApplicationRevision", "Kind", "Life", "RelatedRevision",
        "Category", "DueDate", "Outcome", "Reason", "AnnualGbp", "ExpiresAt", "EventID",
        "ActorUid", "AssigneeUid", "ChangedBy", "DateModified"
    ) VALUES (
        source_id, revision_no, latest_submission, application_no, item."Kind", item."Life", item."RelatedRevision",
        item."Category", item."DueDate", item."Outcome", item."Reason", item."AnnualGbp", item."ExpiresAt",
        event_id, item."ActorUid", item."AssigneeUid", item."ChangedBy", transaction_timestamp()
    );

    INSERT INTO pas."UnderwritingLoading" (
        "QuoteId", "Revision", "Position", "Life", "Benefit", "Kind", "Amount", "ChangedBy", "DateModified"
    )
    SELECT source_id, revision_no, l.ordinality, l."Life", l."Benefit", l."Kind", l."Amount",
           item."ChangedBy", transaction_timestamp()
      FROM unnest(item."Loadings") WITH ORDINALITY l;

    INSERT INTO pas."UnderwritingTerm" (
        "QuoteId", "Revision", "Position", "Life", "Benefit", "Kind", "Reason", "ChangedBy", "DateModified"
    )
    SELECT source_id, revision_no, t.ordinality, t."Life", t."Benefit", t."Kind", t."Reason",
           item."ChangedBy", transaction_timestamp()
      FROM unnest(item."Terms") WITH ORDINALITY t;

    IF item."Kind" = attachment_kind THEN
        INSERT INTO pas."EvidenceContent" (
            "QuoteId", "Revision", "FileName", "MediaType", "Content", "ChangedBy", "DateModified"
        ) VALUES (
            source_id, revision_no, item."FileName", item."MediaType", item."Content",
            item."ChangedBy", transaction_timestamp()
        );
    END IF;

    -- Keep medical details and financial values out of general audit metadata.
    CALL pas."Audit_i"(event_id, record_key, 'Revision', prior::text, revision_no::text);
    CALL pas."Audit_i"(event_id, record_key, 'SubmissionId', NULL, latest_submission::text);
    CALL pas."Audit_i"(event_id, record_key, 'Kind', NULL, item."Kind"::text);
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."UnderwritingAction_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."UnderwritingAction_u" TO pas_api;
