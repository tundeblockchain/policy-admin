\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
SET LOCAL ROLE pas_api;
DO $$
DECLARE
    root_code CONSTANT integer := 1;
    revision_code CONSTANT integer := 2;
    accepted_code CONSTANT integer := 2;
    converted_code CONSTANT integer := 3;
    violated_constraint text;
    actor text := 'synthetic-quotation';
    product uuid := gen_random_uuid();
    rate uuid := gen_random_uuid();
    formula uuid := gen_random_uuid();
    id uuid := gen_random_uuid();
    starts date := DATE '2031-01-01';
    bands pas.cover_band_result[];
    number_one bigint;
    number_two bigint;
    snapshot pas.quote_input;
    covers pas.simulation_cover[];
    benefits pas.simulation_benefit[];
    history pas.stored_quote_result[];
    child_id uuid := gen_random_uuid();
    expiry timestamptz := now() + interval '7 days';
    app_number bigint;
    form_id uuid := gen_random_uuid();
    app_ref text;
    pinned uuid;
    expires timestamptz;
    creator text;
    created timestamptz;
BEGIN
    BEGIN
        PERFORM 1 FROM pas."Quotation";
        RAISE EXCEPTION 'Unexpected direct quote access';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;

    CALL pas."ProductVersion_u"(ROW(product, starts, NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, true, true, false, 1000, 50000, 8, false, ARRAY['A','B'], actor, now()
    )::pas.product_version_result);
    CALL pas."CoverBand_u"(product, ARRAY[250000]::numeric[], actor);
    CALL pas."CoverBand_f"(bands);
    ASSERT EXISTS (SELECT FROM unnest(bands) b WHERE b."ProductVersionId" = product
        AND b."UpperLimits" = ARRAY[250000]::numeric[]);
    BEGIN
        CALL pas."CoverBand_u"(product, ARRAY[100000]::numeric[], actor);
        RAISE EXCEPTION 'Replaced immutable bands';
    EXCEPTION WHEN unique_violation THEN NULL; END;

    CALL pas."RateVersion_u"(product, rate, starts, NULL, ARRAY[36], ARRAY[false],
        ARRAY[NULL]::integer[], ARRAY[NULL]::boolean[], ARRAY[25], ARRAY['Life'], ARRAY['A'],
        ARRAY[0.92], actor, 'Draft');
    CALL pas."FormulaVersion_u"(formula, product, 0, 0, 'AwayFromZero',
        ARRAY[ROW('Life',1,0,0,0,0)]::pas.formula_benefit[], actor);
    CALL pas."QuotationNumber_f"(number_one);
    CALL pas."QuotationNumber_f"(number_two);
    ASSERT number_two > number_one;

    snapshot := ROW(id, 'QUO-TEST-' || number_one, product, rate, formula, NULL, 'test-subject',
        NULL, NULL, starts, DATE '1995-01-01', false, NULL, NULL, 25, 'Annual', 0, 230, 230, 230, actor);
    covers := ARRAY[ROW(id,'Life','A',250000)]::pas.simulation_cover[];
    benefits := ARRAY[ROW(id,false,'Life',0.92,230,0,0,0,0,230)]::pas.simulation_benefit[];
    BEGIN
        CALL pas."Quotation_u"(snapshot, covers, ARRAY[]::pas.simulation_benefit[]);
        RAISE EXCEPTION 'Unmatched covers accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    CALL pas."Quotation_u"(snapshot, covers, benefits);
    -- History checks also exercise legacy quotes without metadata.
    CALL pas."Quotation_f"(NULL, 'test-subject', history);
    ASSERT (history[1])."ExpiresAt" IS NULL;
    ASSERT ((history[1])."Quote")."Reference" = snapshot."Reference";
    ASSERT cardinality((history[1])."Actions") = 0;
    ASSERT ((history[1])."Benefits"[1])."AnnualRate" = 0.92;
    CALL pas."Quotation_f"('other-broker', NULL, history);
    ASSERT cardinality(history) = 0;
    CALL pas."Quotation_f"(NULL, 'other-subject', history);
    ASSERT cardinality(history) = 0;

    CALL pas."QuoteRevision_u"(id, NULL, root_code, expiry, actor);
    snapshot."QuoteId" := child_id;
    snapshot."Reference" := 'QUO-TEST-' || number_two;
    covers := ARRAY[ROW(child_id,'Life','A',250000)]::pas.simulation_cover[];
    benefits := ARRAY[ROW(child_id,false,'Life',0.92,230,0,0,0,0,230)]::pas.simulation_benefit[];
    CALL pas."Quotation_u"(snapshot, covers, benefits);
    CALL pas."QuoteRevision_u"(child_id, id, revision_code, expiry, actor);
    BEGIN
        CALL pas."QuoteAction_u"(child_id, 0, 'Unknown', NULL, actor);
        RAISE EXCEPTION 'Unknown action code accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    CALL pas."ApplicationNumber_f"(app_number);
    -- Distinct actions and references isolate the one-application index from other unique constraints.
    BEGIN
        CALL pas."QuoteAction_u"(child_id, accepted_code, 'Accepted', 'APP-OTHER', actor);
        CALL pas."QuoteAction_u"(child_id, converted_code, 'Converted', 'APP-' || app_number, actor);
        RAISE EXCEPTION 'Duplicate application handoff accepted';
    EXCEPTION WHEN unique_violation THEN
        GET STACKED DIAGNOSTICS violated_constraint = CONSTRAINT_NAME;
        ASSERT violated_constraint = 'QuoteAction_OneApplication';
    END;
    CALL pas."QuoteAction_u"(child_id, accepted_code, 'Accepted', NULL, actor);
    CALL pas."QuoteAction_u"(child_id, converted_code, 'Converted', 'APP-' || app_number, actor);
    BEGIN
        CALL pas."QuoteAction_u"(id, converted_code, 'Converted', 'APP-' || app_number, actor);
        RAISE EXCEPTION 'Reused application reference accepted';
    EXCEPTION WHEN unique_violation THEN NULL; END;
    CALL pas."Quotation_f"(NULL, 'test-subject', history);
    ASSERT (history[1])."ParentId" = id AND (history[1])."ExpiresAt" = expiry;
    ASSERT ((history[1])."Actions"[1])."Action" = accepted_code;
    ASSERT ((history[1])."Actions"[2])."ApplicationReference" = 'APP-' || app_number;
    ASSERT cardinality((history[1])."Actions") = 2 AND cardinality((history[2])."Actions") = 0;

    BEGIN
        PERFORM 1 FROM pas."ApplicationDraft";
        RAISE EXCEPTION 'Unexpected direct draft access';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;
    CALL pas."QuestionnaireVersion_u"(product, form_id, '{}', actor);
    CALL pas."ApplicationDraft_f"(child_id, app_ref, pinned, expires, creator, created);
    ASSERT app_ref IS NULL;
    BEGIN
        CALL pas."ApplicationDraft_u"(id, 'APP-' || app_number, form_id, expiry, actor);
        RAISE EXCEPTION 'Wrong quote linked';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    CALL pas."ApplicationDraft_u"(child_id, 'APP-' || app_number, form_id, expiry, actor);
    BEGIN
        CALL pas."ApplicationDraft_u"(child_id, 'APP-' || app_number, form_id, now(), actor);
        RAISE EXCEPTION 'Duplicate draft created';
    EXCEPTION WHEN unique_violation THEN NULL; END;
    CALL pas."ApplicationDraft_f"(child_id, app_ref, pinned, expires, creator, created);
    ASSERT app_ref = 'APP-' || app_number AND pinned = form_id;
    ASSERT expires = expiry AND creator = actor AND created = now();
END $$;
RESET ROLE;
DO $$ BEGIN
    ASSERT EXISTS (SELECT FROM pas."ApplicationDraft" d JOIN pas."Audit" a USING ("EventID")
        WHERE d."ChangedBy" = 'synthetic-quotation' AND a."Field" = 'QuestionnaireVersionId'
        AND a."After" = d."QuestionnaireVersionId"::text);
    ASSERT EXISTS (
        SELECT FROM pas."Quotation" q JOIN pas."QuotationBenefit" b USING ("QuoteId")
          JOIN pas."Event" e USING ("EventID")
         WHERE q."ChangedBy" = 'synthetic-quotation' AND b."CoverBand" = 'A'
           AND b."TotalGbp" = 230 AND e."Actor" = q."ChangedBy" AND q."AnnualGbp" = 230
    );
END $$;
ROLLBACK;
