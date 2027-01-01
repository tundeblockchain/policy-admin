\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
SET LOCAL ROLE pas_api;
DO $$
DECLARE
    product uuid := gen_random_uuid();
    next_product uuid := gen_random_uuid();
    rate uuid := gen_random_uuid();
    first_formula uuid := gen_random_uuid();
    next_formula uuid := gen_random_uuid();
    first_request uuid := gen_random_uuid();
    next_request uuid := gen_random_uuid();
    product_request uuid := gen_random_uuid();
    successor uuid := gen_random_uuid();
    scenario uuid := gen_random_uuid();
    starts date := '2030-01-01';
    replacement date := '2030-07-01';
    ends date := '2031-01-01';
    maker text := 'maker@example.test';
    checker text := 'checker@example.test';
    settings pas.formula_benefit[] := ARRAY[ROW('Life',1,0,0,0,0)]::pas.formula_benefit[];
    versions pas.formula_version_result[];
    ids uuid[];
    attempts pas.formula_publication_result[];
    products pas.publication_result[];
    imports uuid[]; creators text[];
    submitted bigint; published bigint; second_event bigint; closure bigint;
BEGIN
    BEGIN
        PERFORM 1 FROM pas."FormulaPublication";
        RAISE EXCEPTION 'Unexpected direct table access';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;
    CALL pas."LockAccess"();
    CALL pas."ProductVersion_u"(ROW(product, starts, NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, false, false, false, NULL, NULL, 8, false, ARRAY['A'], maker, now()
    )::pas.product_version_result);
    CALL pas."RateVersion_u"(product, rate, starts, NULL, ARRAY[35], ARRAY[false],
        ARRAY[NULL]::integer[], ARRAY[NULL]::boolean[], ARRAY[20], ARRAY['Life'], ARRAY['A'],
        ARRAY[1.25], maker, 'Draft');
    CALL pas."FormulaVersion_u"(first_formula,product,0,0,'AwayFromZero',settings,maker);
    CALL pas."FormulaVersion_u"(next_formula,product,10,0,'ToEven',settings,maker);
    CALL pas."FormulaEvidence_f"(product,ids,versions);
    ASSERT cardinality(ids) = 0 AND cardinality(versions) = 2;
    ASSERT versions[1]."PolicyFeeGbp" = 10 AND cardinality(versions[1]."Benefits") = 1;
    CALL pas."SimulationBatch_u"(gen_random_uuid(),product,first_formula,rate,next_formula,rate,
        ARRAY[ROW(scenario,starts,35,false,NULL,NULL,20,'Annual')]::pas.simulation_scenario[],
        ARRAY[ROW(scenario,'Life','A',100000)]::pas.simulation_cover[],
        ARRAY[ROW(scenario,false,NULL,0,125,125,125),
              ROW(scenario,true,'MissingRate',NULL,NULL,NULL,NULL)]::pas.simulation_result[],
        ARRAY[ROW(scenario,false,'Life',1.25,125,0,0,0,0,125)]::pas.simulation_benefit[],maker);
    CALL pas."FormulaEvidence_f"(product,ids,versions);
    ASSERT ids = ARRAY[first_formula];
    CALL pas."SimulationBatch_u"(gen_random_uuid(),product,first_formula,rate,next_formula,rate,
        ARRAY[ROW(scenario,starts,35,false,NULL,NULL,20,'Annual')]::pas.simulation_scenario[],
        ARRAY[ROW(scenario,'Life','A',100000)]::pas.simulation_cover[],
        ARRAY[ROW(scenario,false,NULL,0,125,125,125),
              ROW(scenario,true,NULL,0,135,135,135)]::pas.simulation_result[],
        ARRAY[ROW(scenario,false,'Life',1.25,125,0,0,0,0,125),
              ROW(scenario,true,'Life',1.25,125,0,0,0,0,125)]::pas.simulation_benefit[],maker);
    CALL pas."FormulaEvidence_f"(product,ids,versions);
    ASSERT ids @> ARRAY[first_formula,next_formula] AND cardinality(ids) = 2;
    CALL pas."FormulaEvidence_f"(gen_random_uuid(),ids,versions);
    ASSERT cardinality(ids) = 0 AND cardinality(versions) = 0;
    CALL pas."FormulaPublication_f"(product,attempts);
    ASSERT cardinality(attempts) = 0;
    BEGIN
        CALL pas."FormulaPublication_u"(first_request,first_formula,starts,starts,'Pending',
            'maker',maker,NULL,NULL,NULL,NULL,NULL,NULL,submitted);
        RAISE EXCEPTION 'Zero duration accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    CALL pas."FormulaPublication_u"(first_request,first_formula,starts,NULL,'Pending',
        'maker',maker,NULL,NULL,NULL,NULL,NULL,NULL,submitted);
    CALL pas."FormulaPublication_u"(first_request,first_formula,starts,NULL,'Published',
        'checker',checker,'Reviewed','checker',checker,submitted,NULL,NULL,published);
    BEGIN
        CALL pas."FormulaPublication_u"(first_request,first_formula,starts,NULL,'Rejected',
            'checker',checker,'Late','checker',checker,submitted,NULL,NULL,closure);
        RAISE EXCEPTION 'Stale decision accepted';
    EXCEPTION WHEN serialization_failure THEN NULL; END;
    CALL pas."FormulaPublication_u"(next_request,next_formula,replacement,NULL,'Pending',
        'maker',maker,NULL,NULL,NULL,NULL,NULL,NULL,submitted);
    CALL pas."FormulaPublication_u"(next_request,next_formula,replacement,NULL,'Published',
        'checker',checker,NULL,'checker',checker,submitted,NULL,NULL,second_event);
    BEGIN
        CALL pas."FormulaPublication_u"(first_request,first_formula,starts,ends,'Published',
            'checker',checker,NULL,NULL,NULL,published,NULL,next_request,closure);
        RAISE EXCEPTION 'Unrelated closure date accepted';
    EXCEPTION WHEN serialization_failure THEN NULL; END;
    CALL pas."FormulaPublication_u"(first_request,first_formula,starts,replacement,'Published',
        'checker',checker,NULL,NULL,NULL,published,NULL,next_request,closure);
    ASSERT closure = second_event;
    CALL pas."FormulaPublication_f"(product,attempts);
    ASSERT attempts[2]."EffectiveTo" = replacement AND attempts[2]."Reason" = 'Reviewed';
    ASSERT attempts[2]."CreatedBy" = maker AND attempts[2]."Revision" = second_event;

    -- The product replacement and affected formula closure share one event.
    CALL pas."ProductVersion_u"(ROW(next_product, ends, NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, false, false, false, NULL, NULL, 8, false, ARRAY['A'], maker, now()
    )::pas.product_version_result);
    CALL pas."Publication_u"(product_request,product,NULL,'Published',NULL,
        'maker',maker,NULL,NULL,NULL,NULL,'{}','{}','{}');
    CALL pas."Publication_f"(products,imports,creators);
    CALL pas."Publication_u"(successor,next_product,NULL,'Published',NULL,
        'checker',checker,NULL,checker,'checker',NULL,ARRAY[product_request],ARRAY[products[1]."Revision"],ARRAY[ends]);
    CALL pas."FormulaPublication_u"(next_request,next_formula,replacement,ends,'Published',
        'checker',checker,NULL,NULL,NULL,second_event,product_request,NULL,closure);
    CALL pas."FormulaPublication_f"(NULL,attempts);
    ASSERT attempts[1]."EffectiveTo" = ends AND attempts[1]."Revision" = closure;
END $$;
RESET ROLE;
DO $$ BEGIN
    ASSERT EXISTS (
        SELECT FROM pas."FormulaPublication_A" h
          JOIN pas."FormulaPublication" a USING ("Id")
          JOIN pas."Audit" u ON u."EventID" = h."ReplacedBy" AND u."UID" = 'formula-publication:' || h."Id"
          JOIN pas."Publication" p ON p."EventID" = h."ReplacedBy" AND p."EffectiveTo" = a."EffectiveTo"
         WHERE h."EffectiveTo" IS NULL AND u."Field" = 'EffectiveTo' AND u."After" = a."EffectiveTo"::text
           AND u."ChangedBy" = a."ChangedBy" AND h."EventID" <> a."EventID"
    );
END $$;
ROLLBACK;
