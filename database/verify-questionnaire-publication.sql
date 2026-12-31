\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
SET LOCAL ROLE pas_api;
DO $$
DECLARE
    product uuid := gen_random_uuid();
    form_id uuid := gen_random_uuid();
    other_form uuid := gen_random_uuid();
    rule_id uuid := gen_random_uuid();
    request_id uuid := gen_random_uuid();
    maker text := 'maker35@example.test';
    checker text := 'checker35@example.test';
    attempts pas.questionnaire_publication_result[];
    forms pas.questionnaire_version_result[];
    versions pas.rule_version_result[];
    revision bigint;
BEGIN
    BEGIN
        PERFORM 1 FROM pas."QuestionnairePublication";
        RAISE EXCEPTION 'Direct access granted';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;

    CALL pas."QuestionnairePublication_f"(attempts, forms, versions);
    ASSERT cardinality(attempts) = 0 AND cardinality(forms) = 0 AND cardinality(versions) = 0;
    CALL pas."ProductVersion_u"(ROW(product, '2030-01-01', NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, true, false, false, NULL, NULL, 8, false, ARRAY['A'], maker, now()
    )::pas.product_version_result);
    CALL pas."QuestionnaireVersion_u"(product, other_form, '{}', maker);
    CALL pas."QuestionnaireVersion_u"(product, form_id, ARRAY[
        ROW('Seen', 1, 'Any visits?', 'YesNo', true, '{}', NULL, NULL, NULL)
    ]::pas.questionnaire_field[], 'author@example.test');
    CALL pas."RuleVersion_u"(form_id, rule_id, ARRAY[
        ROW('R1', 1, 'Seen', 'Equal', 'Yes', 'Refer', 'Review visits')
    ]::pas.underwriting_rule[], maker);
    BEGIN
        CALL pas."QuestionnairePublication_u"(request_id, other_form, rule_id, 'Pending', NULL,
            'maker', maker, NULL, NULL, NULL);
        RAISE EXCEPTION 'Mismatched rule accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    CALL pas."QuestionnairePublication_u"(request_id, form_id, rule_id, 'Pending', NULL,
        'maker', maker, NULL, NULL, NULL);
    CALL pas."QuestionnairePublication_f"(attempts, forms, versions);
    ASSERT cardinality(attempts) = 1 AND attempts[1]."Id" = request_id;
    ASSERT forms[1]."Fields"[1]."Code" = 'Seen' AND forms[1]."ChangedBy" = 'author@example.test';
    ASSERT versions[1]."Rules"[1]."Operand" = 'Yes' AND versions[1]."ChangedBy" = maker;
    revision := attempts[1]."Revision";
    BEGIN
        CALL pas."QuestionnairePublication_u"(request_id, other_form, rule_id, 'Published', revision,
            'checker', checker, NULL, checker, 'checker');
        RAISE EXCEPTION 'Changed target accepted';
    EXCEPTION WHEN serialization_failure THEN NULL; END;
    BEGIN
        CALL pas."QuestionnairePublication_u"(request_id, form_id, rule_id, 'Published', revision,
            'checker', checker, NULL, checker, NULL);
        RAISE EXCEPTION 'Partial checker accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    CALL pas."QuestionnairePublication_u"(request_id, form_id, rule_id, 'Rejected', revision,
        'checker', checker, 'Review wording', checker, 'checker');
    BEGIN
        CALL pas."QuestionnairePublication_u"(request_id, form_id, rule_id, 'Published', revision,
            'checker', checker, NULL, checker, 'checker');
        RAISE EXCEPTION 'Stale revision accepted';
    EXCEPTION WHEN serialization_failure THEN NULL; END;
    CALL pas."QuestionnairePublication_u"(gen_random_uuid(), form_id, rule_id, 'Pending', NULL,
        'maker', maker, NULL, NULL, NULL);
    CALL pas."QuestionnairePublication_f"(attempts, forms, versions);
    ASSERT cardinality(attempts) = 2 AND attempts[1]."Status" = 'Pending';
    ASSERT attempts[2]."Reason" = 'Review wording' AND attempts[2]."Maker" = maker;
    ASSERT attempts[2]."Checker" = checker AND attempts[2]."ChangedBy" = checker;
END $$;
RESET ROLE;
DO $$
BEGIN
    ASSERT (SELECT count(*) FROM pas."QuestionnairePublication_A") = 1;
    ASSERT EXISTS (
        SELECT FROM pas."QuestionnairePublication_A" a
        JOIN pas."QuestionnairePublication" p ON p."Id" = a."Id" AND p."EventID" = a."ReplacedBy"
        JOIN pas."Audit" t ON t."EventID" = p."EventID"
        WHERE a."ChangedBy" = p."Maker" AND a."DateModified" = transaction_timestamp()
          AND t."ChangedBy" = p."Checker" AND t."Field" = 'Status'
          AND t."Before" = 'Pending' AND t."After" = 'Rejected'
    );
END $$;
ROLLBACK;
