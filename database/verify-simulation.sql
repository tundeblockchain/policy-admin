\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
SET LOCAL ROLE pas_api;
DO $$
DECLARE
    product uuid := gen_random_uuid();
    other_product uuid := gen_random_uuid();
    rate uuid := gen_random_uuid();
    other_rate uuid := gen_random_uuid();
    formula uuid := gen_random_uuid();
    batch uuid := gen_random_uuid();
    scenario uuid := gen_random_uuid();
    starts date := '2030-01-01';
    actor text := 'simulator@example.test';
    definitions pas.formula_benefit[] := ARRAY[
        ROW('Life', 1, 0, 0, 0, 0), ROW('CriticalIllnessAccelerated', 1, 0, 0, 0, 0)
    ]::pas.formula_benefit[];
    versions pas.formula_version_result[];
    matches pas.simulation_rate_result[];
    batches pas.simulation_batch_result[];
    cases pas.simulation_scenario[];
    covers pas.simulation_cover[];
    outcomes pas.simulation_result[];
    items pas.simulation_benefit[];
BEGIN
    BEGIN
        PERFORM 1 FROM pas."FormulaVersion";
        RAISE EXCEPTION 'Unexpected direct table access';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;
    CALL pas."FormulaVersion_f"(product, versions);
    ASSERT cardinality(versions) = 0;

    CALL pas."ProductVersion_u"(ROW(product, starts, NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, true, true, false, 1000, 50000, 8, false, ARRAY['A'], actor, now()
    )::pas.product_version_result);
    CALL pas."ProductVersion_u"(ROW(other_product, starts, NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, false, false, false, NULL, NULL, 8, false, ARRAY['A'], actor, now()
    )::pas.product_version_result);
    CALL pas."RateVersion_u"(product, rate, starts, NULL, ARRAY[36,36,36], ARRAY[false,false,false],
        ARRAY[NULL,NULL,42], ARRAY[NULL,NULL,true], ARRAY[25,25,25],
        ARRAY['Life','CriticalIllnessAccelerated','Life'], ARRAY['A','A','A'], ARRAY[0.92,2.40,3.14], actor, 'Draft');
    CALL pas."RateVersion_u"(other_product, other_rate, starts, NULL, ARRAY[36], ARRAY[false],
        ARRAY[NULL]::integer[], ARRAY[NULL]::boolean[], ARRAY[25], ARRAY['Life'], ARRAY['A'],
        ARRAY[0.91], actor, 'Draft');

    CALL pas."SimulationRate_f"(rate, ARRAY[
        ROW(36,false,NULL,NULL,25,'Life','A'), ROW(36,false,36,false,25,'Life','A'),
        ROW(36,false,NULL,NULL,25,'CriticalIllnessAccelerated','A'), ROW(36,false,42,true,25,'Life','A')
    ]::pas.simulation_rate_key[], matches);
    ASSERT cardinality(matches) = 4 AND matches[1]."AnnualRate" = 0.92;
    ASSERT matches[4]."AnnualRate" = 3.14;
    ASSERT matches[2]."AnnualRate" IS NULL AND matches[3]."AnnualRate" = 2.40;

    CALL pas."FormulaVersion_u"(formula, product, 0, 0, 'AwayFromZero', definitions, actor);
    BEGIN
        CALL pas."FormulaVersion_u"(formula, product, 0, 0, 'ToEven', definitions, actor);
        RAISE EXCEPTION 'Duplicate formula accepted';
    EXCEPTION WHEN unique_violation THEN NULL; END;
    CALL pas."FormulaVersion_f"(product, versions);
    ASSERT cardinality(versions) = 1 AND versions[1]."Rounding" = 'AwayFromZero';
    ASSERT versions[1]."ChangedBy" = actor AND cardinality(versions[1]."Benefits") = 2;

    cases := ARRAY[ROW(scenario, starts, 36, false, NULL, NULL, 25, 'Monthly')]::pas.simulation_scenario[];
    covers := ARRAY[ROW(scenario,'Life','A',250000),
                     ROW(scenario,'CriticalIllnessAccelerated','A',50000)]::pas.simulation_cover[];
    outcomes := ARRAY[ROW(scenario,false,NULL,0,350,29.17,29.13),
                       ROW(scenario,true,NULL,0,350,29.17,29.13)]::pas.simulation_result[];
    items := ARRAY[
        ROW(scenario,false,'Life',0.92,230,0,0,0,0,230),
        ROW(scenario,false,'CriticalIllnessAccelerated',2.40,120,0,0,0,0,120),
        ROW(scenario,true,'Life',0.92,230,0,0,0,0,230),
        ROW(scenario,true,'CriticalIllnessAccelerated',2.40,120,0,0,0,0,120)
    ]::pas.simulation_benefit[];
    BEGIN
        CALL pas."SimulationBatch_u"(batch,product,formula,rate,formula,other_rate,cases,covers,outcomes,items,actor);
        RAISE EXCEPTION 'Cross-product reference accepted';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    BEGIN
        CALL pas."SimulationBatch_u"(batch,product,formula,rate,formula,rate,cases,covers,outcomes,items[1:3],actor);
        RAISE EXCEPTION 'Incomplete breakdown accepted';
    EXCEPTION WHEN check_violation THEN NULL; END;
    -- Retrying the same identifier proves that the previous write and event were rolled back.
    CALL pas."SimulationBatch_u"(batch,product,formula,rate,formula,rate,cases,covers,outcomes,items,actor);
    CALL pas."SimulationBatch_f"(product,batch,batches,cases,covers,outcomes,items);
    ASSERT cardinality(batches) = 1 AND batches[1]."BatchId" = batch AND batches[1]."ChangedBy" = actor;
    ASSERT cardinality(cases) = 1 AND cardinality(covers) = 2;
    ASSERT cardinality(outcomes) = 2 AND outcomes[1]."AnnualGbp" = 350 AND outcomes[2]."IsProposed";
    ASSERT outcomes[2]."RegularInstalmentGbp" = 29.17 AND outcomes[2]."LastInstalmentGbp" = 29.13;
    ASSERT cardinality(items) = 4 AND items[1]."TotalGbp" = 120;
    CALL pas."SimulationBatch_f"(other_product,batch,batches,cases,covers,outcomes,items);
    ASSERT cardinality(batches) = 0 AND cardinality(cases) = 0 AND cardinality(items) = 0;
    CALL pas."SimulationBatch_f"(product,NULL,batches,cases,covers,outcomes,items);
    ASSERT cardinality(batches) = 1 AND cardinality(outcomes) = 0 AND cardinality(covers) = 0;

    -- A missing joint rate has a retained failure and no invented premium or per-benefit result.
    batch := gen_random_uuid();
    cases := ARRAY[ROW(scenario, starts, 36, false, 36, false, 25, 'Monthly')]::pas.simulation_scenario[];
    covers := ARRAY[ROW(scenario,'Life','A',250000)]::pas.simulation_cover[];
    outcomes := ARRAY[
        ROW(scenario,false,'MissingJointRate',NULL,NULL,NULL,NULL),
        ROW(scenario,true,'MissingJointRate',NULL,NULL,NULL,NULL)
    ]::pas.simulation_result[];
    CALL pas."SimulationBatch_u"(batch,product,formula,rate,formula,rate,cases,covers,outcomes,'{}',actor);
    CALL pas."SimulationBatch_f"(product,batch,batches,cases,covers,outcomes,items);
    ASSERT cardinality(outcomes) = 2 AND outcomes[1]."FailureCode" = 'MissingJointRate';
    ASSERT outcomes[2]."AnnualGbp" IS NULL AND cardinality(items) = 0;
END $$;
RESET ROLE;
DO $$ BEGIN
    ASSERT EXISTS (
        SELECT FROM pas."SimulationBatch" b
          JOIN pas."Event" e USING ("EventID")
          JOIN pas."Audit" a USING ("EventID")
         WHERE e."Operation" = 'simulation.batch.create' AND b."ChangedBy" = e."Actor"
           AND a."ChangedBy" = b."ChangedBy" AND a."DateModified" = b."DateModified"
           AND a."Field" = 'ProposedRateVersionId' AND a."After" = b."ProposedRateVersionId"::text
    );
END $$;
ROLLBACK;
