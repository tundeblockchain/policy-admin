\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
SET LOCAL ROLE pas_api;
DO $$
DECLARE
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
END $$;
RESET ROLE;
DO $$ BEGIN
    ASSERT EXISTS (
        SELECT FROM pas."Quotation" q JOIN pas."QuotationBenefit" b USING ("QuoteId")
          JOIN pas."Event" e USING ("EventID")
         WHERE q."ChangedBy" = 'synthetic-quotation' AND b."CoverBand" = 'A'
           AND b."TotalGbp" = 230 AND e."Actor" = q."ChangedBy" AND q."AnnualGbp" = 230
    );
END $$;
ROLLBACK;
