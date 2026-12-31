\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
SET LOCAL ROLE pas_api;
DO $$
DECLARE
    first_product uuid := gen_random_uuid();
    successor uuid := gen_random_uuid();
    rate uuid := gen_random_uuid();
    first_request uuid := gen_random_uuid();
    next_request uuid := gen_random_uuid();
    rate_request uuid := gen_random_uuid();
    first_start date := '2030-01-01';
    next_start date := '2030-07-01';
    maker text := 'author@example.test';
    checker text := 'reviewer@example.test';
    products pas.product_version_result[];
    requests pas.publication_result[];
    imports uuid[]; creators text[];
    product_ids uuid[]; starts date[]; ends date[]; statuses text[]; sizes integer[];
    first_revision bigint; rate_revision bigint; next_revision bigint;
BEGIN
    CALL pas."Publication_f"(requests, imports, creators);
    ASSERT cardinality(requests) = 0 AND cardinality(imports) = 0 AND cardinality(creators) = 0;
    BEGIN
        PERFORM 1 FROM pas."Publication";
        RAISE EXCEPTION 'Unexpected direct publication access';
    EXCEPTION WHEN insufficient_privilege THEN NULL; END;

    CALL pas."ProductVersion_u"(ROW(first_product, first_start, NULL, 'Draft', 18, 65, 85, 5, 50,
        10000, 5000000, true, true, false, false, NULL, NULL, 8, false, ARRAY['A'], maker, now()
    )::pas.product_version_result);
    CALL pas."ProductVersion_u"(ROW(successor, next_start, NULL, 'Draft', 21, 60, 80, 5, 40,
        10000, 5000000, true, false, false, false, NULL, NULL, 8, false, ARRAY['A'], maker, now()
    )::pas.product_version_result);
    CALL pas."RateVersion_u"(first_product, rate, first_start, NULL, ARRAY[35], ARRAY[false],
        ARRAY[NULL]::integer[], ARRAY[NULL]::boolean[], ARRAY[20], ARRAY['Life'], ARRAY['A'],
        ARRAY[1.25], 'rater@example.test', 'Draft');

    CALL pas."LockAccess"();
    CALL pas."Publication_u"(first_request, first_product, NULL, 'Pending', NULL,
        'maker', maker, NULL, NULL, NULL, NULL, '{}', '{}', '{}');
    CALL pas."Publication_f"(requests, imports, creators);
    ASSERT imports = ARRAY[rate] AND creators = ARRAY['rater@example.test'];
    ASSERT requests[1]."CreatedBy" = maker AND requests[1]."Id" = first_request;
    first_revision := requests[1]."Revision";
    CALL pas."Publication_u"(first_request, first_product, NULL, 'Published', first_revision,
        'checker', checker, 'Reviewed', checker, 'checker', NULL, '{}', '{}', '{}');
    BEGIN
        CALL pas."Publication_u"(first_request, first_product, NULL, 'Rejected', first_revision,
            'other', 'late@example.test', 'Late', 'late@example.test', 'other', NULL, '{}', '{}', '{}');
        RAISE EXCEPTION 'Expected stale decision';
    EXCEPTION WHEN serialization_failure THEN NULL; END;

    CALL pas."Publication_f"(requests, imports, creators);
    first_revision := requests[1]."Revision";
    BEGIN
        CALL pas."Publication_u"(rate_request, successor, rate, 'Pending', NULL,
            'maker', maker, NULL, NULL, NULL, NULL, '{}', '{}', '{}');
        RAISE EXCEPTION 'Mismatched product and import';
    EXCEPTION WHEN foreign_key_violation THEN NULL; END;
    CALL pas."Publication_u"(rate_request, first_product, rate, 'Pending', NULL,
        'maker', maker, NULL, NULL, NULL, NULL, '{}', '{}', '{}');
    CALL pas."Publication_f"(requests, imports, creators);
    ASSERT requests[1]."CreatedBy" = 'rater@example.test';
    CALL pas."Publication_u"(rate_request, first_product, rate, 'Published', requests[1]."Revision",
        'checker', checker, NULL, checker, 'checker', NULL, '{}', '{}', '{}');
    CALL pas."Publication_f"(requests, imports, creators);
    rate_revision := requests[1]."Revision";

    CALL pas."Publication_u"(next_request, successor, NULL, 'Pending', NULL,
        'maker', maker, NULL, NULL, NULL, NULL, '{}', '{}', '{}');
    CALL pas."Publication_f"(requests, imports, creators);
    next_revision := requests[1]."Revision";
    BEGIN
        CALL pas."Publication_u"(next_request, successor, NULL, 'Published', next_revision,
            'other', 'second@example.test', NULL, 'second@example.test', 'other', NULL,
            ARRAY[first_request, rate_request], ARRAY[first_revision, first_revision], ARRAY[next_start, next_start]);
        RAISE EXCEPTION 'Expected stale predecessor';
    EXCEPTION WHEN serialization_failure THEN NULL; END;
    CALL pas."ProductVersion_f"(products);
    ASSERT products[1]."Status" = 'Pending' AND products[2]."EffectiveTo" IS NULL;

    CALL pas."Publication_u"(next_request, successor, NULL, 'Published', next_revision,
        'other', 'second@example.test', NULL, 'second@example.test', 'other', NULL,
        ARRAY[first_request, rate_request], ARRAY[first_revision, rate_revision], ARRAY[next_start, next_start]);
    CALL pas."ProductVersion_f"(products);
    CALL pas."RateVersion_f"(imports, product_ids, starts, ends, statuses, sizes);
    ASSERT products[1]."Status" = 'Published' AND products[1]."EffectiveFrom" = next_start;
    ASSERT products[2]."EffectiveTo" = next_start AND products[2]."ChangedBy" = maker;
    ASSERT ends = ARRAY[next_start] AND statuses = ARRAY['Published'];
END $$;
RESET ROLE;

DO $$
DECLARE
    decision bigint;
BEGIN
    SELECT "EventID" INTO STRICT decision FROM pas."Event" WHERE "Actor" = 'second@example.test';
    ASSERT (SELECT count(*) FROM pas."Publication_A" WHERE "ReplacedBy" = decision) = 3;
    ASSERT (SELECT count(*) FROM pas."Publication_A"
             WHERE "ReplacedBy" = decision AND "Checker" = 'reviewer@example.test'
               AND "ChangedBy" = 'reviewer@example.test' AND "EffectiveTo" IS NULL) = 2;
    ASSERT (SELECT count(*) FROM pas."Audit" WHERE "EventID" = decision AND "Field" = 'EffectiveTo') = 2;
    ASSERT (SELECT count(*) FROM pas."Publication" WHERE "EventID" = decision AND "CheckerUid" = 'checker') = 2;
    ASSERT NOT EXISTS (SELECT FROM pas."ProductVersion" WHERE "EffectiveTo" IS NOT NULL);
    ASSERT NOT EXISTS (SELECT FROM pas."RateVersion" WHERE "EffectiveTo" IS NOT NULL);
END $$;
DO $$
DECLARE
    product uuid; prior uuid; candidate uuid := gen_random_uuid();
    page pas.publication_rate_result[]; matches bigint;
BEGIN
    SELECT "ProductVersionId", "RateVersionId" INTO STRICT product, prior FROM pas."RateVersion";
    SET LOCAL ROLE pas_api;
    CALL pas."RateVersion_u"(product, candidate, '2030-06-01', NULL,
        ARRAY[35,35,35,35], ARRAY[false,false,false,false],
        ARRAY[NULL,42,NULL,NULL]::integer[], ARRAY[NULL,true,NULL,NULL]::boolean[],
        ARRAY[20,20,20,20], ARRAY['Life','Life','Life','Illness'], ARRAY['A','A','B','A'],
        ARRAY[1.51,2.42,2.32,1.71], 'rater@example.test', 'Draft');
    CALL pas."PublicationRates_f"(candidate, prior, NULL, NULL, NULL, NULL, NULL, 0, 1, page, matches);
    ASSERT matches = 4 AND cardinality(page) = 1 AND page[1]."SecondAge" = 42;
    ASSERT page[1]."PreviousRate" IS NULL;
    CALL pas."PublicationRates_f"(candidate, prior, 42, false, NULL, NULL, NULL, 0, 2, page, matches);
    ASSERT matches = 0 AND cardinality(page) = 0;
    CALL pas."PublicationRates_f"(candidate, prior, 42, true, 20, 'Life', 'A', 0, 2, page, matches);
    ASSERT matches = 1 AND page[1]."AnnualRate" = 2.42 AND page[1]."PreviousRate" IS NULL;
    CALL pas."PublicationRates_f"(candidate, prior, 35, false, 20, 'Life', 'A', 1, 1, page, matches);
    ASSERT matches = 2 AND page[1]."AnnualRate" = 1.51 AND page[1]."PreviousRate" = 1.25;
    CALL pas."PublicationRates_f"(candidate, prior, NULL, NULL, NULL, NULL, 'B', 0, 1, page, matches);
    ASSERT matches = 1 AND page[1]."PreviousRate" IS NULL;
    CALL pas."PublicationRates_f"(candidate, NULL, NULL, NULL, NULL, NULL, NULL, 4, 1, page, matches);
    ASSERT matches = 4 AND cardinality(page) = 0;
END $$;
ROLLBACK;
