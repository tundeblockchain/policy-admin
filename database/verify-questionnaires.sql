\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
SET LOCAL ROLE pas_api;
DO $$
DECLARE
    product uuid := gen_random_uuid();
    form_id uuid := gen_random_uuid();
    next_form uuid := gen_random_uuid();
    initial uuid := gen_random_uuid();
    revised uuid := gen_random_uuid();
    run_id uuid := gen_random_uuid();
    actor text := 'pas35@example.test';
    forms pas.questionnaire_version_result[];
    versions pas.rule_version_result[];
    simulations pas.rule_simulation_result[];
    fields pas.questionnaire_field[] := ARRAY[
        ROW('Evidence', 4, 'Fictional evidence', 'Attachment', false, '{}', 'Visits', NULL, NULL),
        ROW('Seen', 1, 'Any visits?', 'YesNo', true, '{}', NULL, NULL, NULL),
        ROW('Visits', 2, 'Details', 'RepeatableGroup', true, '{}', NULL, 'Seen', 'Yes'),
        ROW('Kind', 3, 'Visit type', 'SingleChoice', true, '{Routine,Other}', 'Visits', NULL, NULL)
    ]::pas.questionnaire_field[];
    rules pas.underwriting_rule[] := ARRAY[
        ROW('R2', 2, 'Kind', 'Equal', 'Other', 'Refer', 'Check visit'),
        ROW('R1', 1, 'Seen', 'Equal', 'Yes', 'Accept', 'Synthetic example')
    ]::pas.underwriting_rule[];
    answers pas.simulation_answer[] := ARRAY[
        ROW('Seen', 0, '{Yes}'), ROW('Visits', 0, '{2}'),
        ROW('Kind', 1, '{Routine}'), ROW('Kind', 2, '{Other}'),
        ROW('Evidence', 2, '{10000000-0000-0000-0000-000000000035}')
    ]::pas.simulation_answer[];
BEGIN
    BEGIN
        PERFORM 1 FROM pas."SimulationAnswer";
        RAISE EXCEPTION 'Direct answer access granted';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;

    CALL pas."QuestionnaireVersion_f"(product, forms);
    CALL pas."RuleVersion_f"(form_id, versions);
    CALL pas."RuleSimulation_f"(initial, simulations);
    ASSERT cardinality(forms) = 0 AND cardinality(versions) = 0 AND cardinality(simulations) = 0;

    CALL pas."ProductVersion_u"(ROW(product, '2030-01-01', NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, true, false, false, NULL, NULL, 8, false, ARRAY['A'], actor, now()
    )::pas.product_version_result);
    CALL pas."QuestionnaireVersion_u"(product, form_id, fields, actor);
    CALL pas."QuestionnaireVersion_u"(product, next_form, fields, actor);
    CALL pas."QuestionnaireVersion_f"(product, forms);
    ASSERT cardinality(forms) = 2 AND forms[1]."QuestionnaireVersionId" = next_form;
    ASSERT forms[2]."Fields"[1]."Code" = 'Seen' AND forms[2]."Fields"[2]."VisibleWhenCode" = 'Seen';
    ASSERT forms[2]."Fields"[3]."Options" = ARRAY['Routine','Other'];
    ASSERT forms[2]."Fields"[4]."ParentCode" = 'Visits' AND forms[2]."ChangedBy" = actor;

    CALL pas."RuleVersion_u"(form_id, initial, rules, actor);
    CALL pas."RuleSimulation_u"(run_id, product, form_id, initial, 'Synthetic', 'Refer',
        ARRAY['R2','R1'], answers, actor);
    CALL pas."RuleVersion_u"(form_id, revised, rules[2:2], actor);
    CALL pas."RuleVersion_f"(form_id, versions);
    ASSERT cardinality(versions) = 2 AND versions[1]."RuleVersionId" = revised;
    ASSERT versions[2]."Rules"[1]."Code" = 'R1' AND versions[2]."Rules"[2]."Code" = 'R2';
    CALL pas."RuleSimulation_u"(gen_random_uuid(), product, form_id, revised, 'No matches', 'Refer',
        '{}', ARRAY[ROW('Seen', 0, '{No}')]::pas.simulation_answer[], actor);
    CALL pas."RuleSimulation_f"(revised, simulations);
    ASSERT cardinality(simulations) = 1 AND cardinality(simulations[1]."MatchedRuleCodes") = 0;

    BEGIN
        CALL pas."QuestionnaireVersion_u"(product, gen_random_uuid(), fields[1:1], actor);
        RAISE EXCEPTION 'Cross-version group accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    BEGIN
        CALL pas."RuleSimulation_u"(run_id, product, form_id, initial, 'Replay', 'Decline', '{}', '{}', actor);
        RAISE EXCEPTION 'Simulation replay accepted';
    EXCEPTION WHEN unique_violation THEN NULL; END;
    BEGIN
        CALL pas."RuleSimulation_u"(gen_random_uuid(), product, next_form, initial, 'Mismatch', 'Refer',
            '{}', '{}', actor);
        RAISE EXCEPTION 'Wrong form accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    BEGIN
        CALL pas."RuleSimulation_u"(gen_random_uuid(), product, form_id, initial, 'Mismatch', 'Refer',
            ARRAY['Missing'], answers, actor);
        RAISE EXCEPTION 'Unknown rule accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;

    CALL pas."RuleSimulation_f"(initial, simulations);
    ASSERT cardinality(simulations) = 1 AND simulations[1]."SimulationId" = run_id;
    ASSERT simulations[1]."ProductVersionId" = product AND simulations[1]."QuestionnaireVersionId" = form_id;
    ASSERT simulations[1]."Outcome" = 'Refer' AND simulations[1]."MatchedRuleCodes" = ARRAY['R2','R1'];
    ASSERT simulations[1]."Answers"[2]."Values" = ARRAY['Routine'];
    ASSERT simulations[1]."Answers"[3]."Values" = ARRAY['Other'];
    ASSERT simulations[1]."Answers"[1]."Values" = ARRAY['10000000-0000-0000-0000-000000000035'];
    ASSERT simulations[1]."DateModified" = transaction_timestamp();
END $$;
RESET ROLE;
DO $$
BEGIN
    ASSERT (SELECT count(*) FROM pas."Event" WHERE "Actor" = 'pas35@example.test') = 7;
    ASSERT (SELECT count(*) FROM pas."Audit" a JOIN pas."RuleSimulation" s USING ("EventID")
        WHERE a."ChangedBy" = 'pas35@example.test' AND a."Field" = 'Outcome' AND a."After" = s."Outcome") = 2;
    ASSERT NOT EXISTS (SELECT FROM pas."Audit" a JOIN pas."RuleSimulation" s USING ("EventID")
        WHERE a."Field" NOT IN ('Outcome', 'RuleVersionId'));
END $$;
ROLLBACK;
