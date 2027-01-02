-- Included inside verify-application.sql's synthetic transaction, as pas_api.
DO $$
DECLARE
    id uuid := current_setting('verify.quote_id')::uuid;
    actions pas.underwriting_action[];
    item pas.underwriting_action;
    bytes bytea;
    reassign CONSTANT integer := 11;
    attach CONSTANT integer := 12;
    renew CONSTANT integer := 13;
    max_bytes CONSTANT integer := 5 * 1024 * 1024;
BEGIN
    CALL pas."UnderwritingAction_f"(id, actions);
    item := actions[1];
    item."Kind" := renew;
    item."Terms" := ARRAY[ROW(1, 1, 1, 'Fictional exclusion'), ROW(2, 2, 2, 'Fictional removal')]
        ::pas.underwriting_term[];
    CALL pas."UnderwritingAction_u"(id, 3, item);
    item."Terms" := '{}';
    item."Loadings" := '{}';
    item."Kind" := reassign;
    item."AssigneeUid" := 'demo-reviewer';
    CALL pas."UnderwritingAction_u"(id, 4, item);

    item."AssigneeUid" := NULL;
    item."Kind" := attach;
    item."Life" := 1;
    item."FileName" := 'sample.pdf';
    item."MediaType" := 'application/pdf';
    item."Content" := convert_to(repeat('a', max_bytes + 1), 'UTF8');
    BEGIN
        CALL pas."UnderwritingAction_u"(id, 5, item);
        RAISE EXCEPTION 'Oversized attachment accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    item."Content" := substring(item."Content" FROM 1 FOR max_bytes);
    CALL pas."UnderwritingAction_u"(id, 5, item);
    CALL pas."UnderwritingAction_f"(id, actions);
    ASSERT cardinality(actions) = 6 AND actions[1]."Revision" = 6;
    ASSERT actions[1]."FileName" = item."FileName" AND actions[1]."MediaType" = item."MediaType";
    ASSERT actions[1]."Content" IS NULL;
    ASSERT actions[2]."AssigneeUid" = 'demo-reviewer';
    ASSERT actions[3]."Terms"[1]."Reason" = 'Fictional exclusion';
    ASSERT actions[3]."Terms"[2]."Kind" = 2 AND actions[3]."Terms"[2]."Life" = 2;
    CALL pas."EvidenceContent_f"(id, 6, bytes);
    ASSERT bytes = item."Content";
    CALL pas."EvidenceContent_f"(gen_random_uuid(), 6, bytes);
    ASSERT bytes IS NULL;
    CALL pas."EvidenceContent_f"(id, 5, bytes);
    ASSERT bytes IS NULL;
    BEGIN
        PERFORM 1 FROM pas."EvidenceContent";
        RAISE EXCEPTION 'Unexpected direct attachment access';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;
END $$;
