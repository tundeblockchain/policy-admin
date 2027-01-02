\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
SET LOCAL ROLE pas_api;
DO $$
DECLARE
    actor text := 'synthetic-application';
    product uuid := gen_random_uuid();
    rate uuid := gen_random_uuid();
    formula uuid := gen_random_uuid();
    id uuid := gen_random_uuid();
    form_id uuid := gen_random_uuid();
    rule_id uuid := gen_random_uuid();
    submission uuid := gen_random_uuid();
    starts date := DATE '2031-01-01';
    snapshot pas.quote_input;
    history pas.application_revision[];
    lives pas.application_life[];
    none pas.application_match[] := '{}';
    answers pas.simulation_answer[] := ARRAY[ROW('Seen',0,ARRAY['Yes'])]::pas.simulation_answer[];
    converted CONSTANT integer := 3;
    referred CONSTANT integer := 5;
    manual CONSTANT integer := 2;
    actions pas.underwriting_action[];
    item pas.underwriting_action;
    evidence CONSTANT integer := 2;
    offer CONSTANT integer := 5;
BEGIN
    BEGIN
        PERFORM 1 FROM pas."ApplicationAnswer";
        RAISE EXCEPTION 'Unexpected direct answer access';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;

    CALL pas."ProductVersion_u"(ROW(product, starts, NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, true, true, false, 1000, 50000, 8, false, ARRAY['A','B'], actor, now()
    )::pas.product_version_result);
    CALL pas."RateVersion_u"(product, rate, starts, NULL, ARRAY[36], ARRAY[false],
        ARRAY[NULL]::integer[], ARRAY[NULL]::boolean[], ARRAY[25], ARRAY['Life'], ARRAY['A'],
        ARRAY[0.92], actor, 'Draft');
    CALL pas."FormulaVersion_u"(formula, product, 0, 0, 'AwayFromZero',
        ARRAY[ROW('Life',1,0,0,0,0)]::pas.formula_benefit[], actor);
    snapshot := ROW(id, 'QUO-TEST-' || id, product, rate, formula, NULL, 'test-subject',
        'CUS-TEST-1', 'CUS-TEST-2', starts, DATE '1995-01-01', false, DATE '1995-01-01', false,
        25, 'Annual', 0, 230, 230, 230, actor);
    CALL pas."Quotation_u"(snapshot, ARRAY[ROW(id,'Life','A',250000)]::pas.simulation_cover[],
        ARRAY[ROW(id,false,'Life',0.92,230,0,0,0,0,230)]::pas.simulation_benefit[]);
    CALL pas."QuestionnaireVersion_u"(product, form_id, ARRAY[
        ROW('Seen', 1, 'Any visits?', 'YesNo', true, '{}', NULL, NULL, NULL)
    ]::pas.questionnaire_field[], actor);
    CALL pas."RuleVersion_u"(form_id, rule_id, ARRAY[
        ROW('R2', 1, 'Seen', 'Equal', 'Yes', 'Refer', 'Review visits'),
        ROW('R1', 2, 'Seen', 'Equal', 'Yes', 'Refer', 'Check evidence')
    ]::pas.underwriting_rule[], actor);
    CALL pas."QuoteAction_u"(id, converted, 'Converted','APP-'||id,actor);
    CALL pas."ApplicationDraft_u"(id,'APP-'||id,form_id,now()+interval '90 days',actor);
    CALL pas."ApplicationRevision_f"(id,history);
    ASSERT cardinality(history) = 0;
    lives := ARRAY[ROW(1,answers,false,false,NULL,NULL,NULL,none)]::pas.application_life[];
    CALL pas."ApplicationRevision_u"(id,0,NULL,lives,actor);
    BEGIN
        CALL pas."ApplicationRevision_u"(id,0,NULL,lives,actor);
        RAISE EXCEPTION 'Overwrote a newer draft';
    EXCEPTION WHEN serialization_failure THEN NULL; END;
    BEGIN
        CALL pas."ApplicationRevision_u"(id,1,submission,ARRAY[
            ROW(1,answers,true,true,rule_id,0,manual,none)
        ]::pas.application_life[],actor);
        RAISE EXCEPTION 'Invalid outcome accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    BEGIN
        CALL pas."ApplicationRevision_u"(id,1,NULL,ARRAY[
            ROW(1,ARRAY[ROW('Unknown',0,ARRAY['Yes'])]::pas.simulation_answer[],false,false,NULL,NULL,NULL,none)
        ]::pas.application_life[],actor);
        RAISE EXCEPTION 'Unknown answer accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;

    CALL pas."ApplicationRevision_u"(id,1,submission,ARRAY[
        ROW(1,answers,true,true,rule_id,referred,manual,ARRAY[
            ROW('R2',referred,'Review visits'), ROW('R1',referred,'Check evidence')
        ]::pas.application_match[]),
        ROW(2,ARRAY[ROW('Seen',0,ARRAY['No'])]::pas.simulation_answer[],true,true,rule_id,referred,manual,none)
    ]::pas.application_life[],actor);
    -- Check the new action contract through the restricted role, including failed child writes.
    CALL pas."UnderwritingAction_f"(id,actions);
    ASSERT cardinality(actions) = 0;
    item := ROW(NULL, submission, evidence, 1, NULL, 1, starts, NULL, 'Synthetic', NULL, NULL,
                actor, NULL, '{}', 'demo-actor', NULL, '{}', NULL, NULL, NULL)::pas.underwriting_action;
    CALL pas."UnderwritingAction_u"(id,0,item);
    BEGIN
        CALL pas."UnderwritingAction_u"(id,0,item);
        RAISE EXCEPTION 'Stale action accepted';
    EXCEPTION WHEN serialization_failure THEN NULL; END;
    item."Kind" := 0;
    BEGIN
        CALL pas."UnderwritingAction_u"(id,1,item);
        RAISE EXCEPTION 'Invalid kind accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    item := ROW(NULL, submission, offer, NULL, 1, NULL, NULL, NULL, NULL, 123.45, now(),
                actor, NULL, ARRAY[ROW(1,1,1,0.0000001)]::pas.underwriting_loading[], 'demo-actor',
                NULL, '{}', NULL, NULL, NULL);
    BEGIN
        CALL pas."UnderwritingAction_u"(id,1,item);
        RAISE EXCEPTION 'Invalid loading precision accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    item."Loadings" := ARRAY[ROW(2,1,1,0.000001),ROW(1,1,2,10)]::pas.underwriting_loading[];
    CALL pas."UnderwritingAction_u"(id,1,item);
    CALL pas."UnderwritingAction_f"(id,actions);
    ASSERT cardinality(actions) = 2 AND actions[1]."Revision" = 2;
    ASSERT actions[1]."Loadings"[1]."Life" = 2 AND actions[1]."Loadings"[2]."Amount" = 10;
    ASSERT actions[1]."RelatedRevision" = 1 AND actions[1]."AnnualGbp" = 123.45;
    ASSERT actions[2]."ActorUid" = 'demo-actor' AND actions[2]."ChangedBy" = actor;
    ASSERT actions[2]."DueDate" = starts AND cardinality(actions[2]."Loadings") = 0;
    CALL pas."ApplicationRevision_u"(id,2,NULL,lives,actor);
    BEGIN
        CALL pas."UnderwritingAction_u"(id,2,item);
        RAISE EXCEPTION 'Action on superseded submission accepted';
    EXCEPTION WHEN serialization_failure THEN NULL; END;
    BEGIN
        PERFORM 1 FROM pas."UnderwritingAction";
        RAISE EXCEPTION 'Unexpected direct action access';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;
    CALL pas."ApplicationRevision_f"(id,history);
    ASSERT cardinality(history) = 3 AND history[1]."Revision" = 3;
    ASSERT history[2]."SubmissionId" = submission AND history[2]."ChangedBy" = actor;
    ASSERT history[2]."Lives"[1]."Matches"[1]."Code" = 'R2';
    ASSERT history[2]."Lives"[1]."Matches"[2]."Reason" = 'Check evidence';
    ASSERT history[2]."Lives"[2]."Answers"[1]."Values" = ARRAY['No'];
    ASSERT history[2]."Lives"[2]."Disposition" = manual;
    ASSERT cardinality(history[2]."Lives"[2]."Matches") = 0;
    ASSERT NOT history[3]."Lives"[1]."Consent" AND cardinality(history[3]."Lives") = 1;
    -- Number actions across all submissions. The caller explicitly relates any carried work.
    item."SubmissionId" := gen_random_uuid();
    CALL pas."ApplicationRevision_u"(id,3,item."SubmissionId",history[2]."Lives",actor);
    CALL pas."UnderwritingAction_u"(id,2,item);
    CALL pas."UnderwritingAction_f"(id,actions);
    ASSERT cardinality(actions) = 3 AND actions[1]."Revision" = 3;
    ASSERT actions[1]."SubmissionId" = item."SubmissionId" AND actions[2]."SubmissionId" = submission;
    PERFORM set_config('verify.quote_id', id::text, true);
END $$;
\ir verify-underwriting.sql
ROLLBACK;
