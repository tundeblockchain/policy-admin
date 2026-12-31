/*
 * Description: Read a page of candidate rates and the matching previous values, in unique key order.
 * Parameters: RateVersionId and optional PreviousRateVersionId are selected by the service.
 *             Age and Smoker apply to the same life in either position. TermYears, BenefitCode
 *             and CoverBand are exact matches. NULL omits a filter. Skip is the zero-based offset.
 *             Take is the requested page size. Rows is empty beyond the last page. Total counts
 *             all filtered rows. PreviousRate is NULL for absent keys or no comparison version.
 * Amendments:
 *   PAS-37  Add typed, filtered rate review and export.
 */
CREATE PROCEDURE pas."PublicationRates_f"(
    IN "RateVersionId" uuid,
    IN "PreviousRateVersionId" uuid,
    IN "Age" integer,
    IN "Smoker" boolean,
    IN "TermYears" integer,
    IN "BenefitCode" text,
    IN "CoverBand" text,
    IN "Skip" integer,
    IN "Take" integer,
    OUT "Rows" pas.publication_rate_result[],
    OUT "Total" bigint
)
LANGUAGE plpgsql SECURITY DEFINER
SET search_path = pg_catalog
SET plan_cache_mode = force_custom_plan
AS $$
DECLARE
    candidate ALIAS FOR "RateVersionId";
    term ALIAS FOR "TermYears";
    benefit ALIAS FOR "BenefitCode";
    band ALIAS FOR "CoverBand";
BEGIN
    IF "Skip" IS NULL OR "Skip" < 0 OR "Take" IS NULL OR "Take" <= 0 THEN
        RAISE EXCEPTION 'Invalid rate page' USING ERRCODE = '22023';
    END IF;

    -- Inline filters so the ordered page can stop at the limit without buffering the entire grid.
    WITH eligible AS NOT MATERIALIZED (
        SELECT r."FirstAge", r."FirstSmoker", r."SecondAge", r."SecondSmoker",
               r."TermYears", r."BenefitCode", r."CoverBand", r."AnnualRate"
          FROM pas."Rate" r
         WHERE r."RateVersionId" = candidate
           AND (term IS NULL OR r."TermYears" = term)
           AND (benefit IS NULL OR r."BenefitCode" = benefit)
           AND (band IS NULL OR r."CoverBand" = band)
           AND (
               (("Age" IS NULL OR r."FirstAge" = "Age") AND ("Smoker" IS NULL OR r."FirstSmoker" = "Smoker"))
               OR
               (("Age" IS NULL OR r."SecondAge" = "Age") AND ("Smoker" IS NULL OR r."SecondSmoker" = "Smoker"))
           )
    ), page AS (
        SELECT e.* FROM eligible e
         ORDER BY e."FirstAge", e."FirstSmoker", e."SecondAge", e."SecondSmoker",
                  e."TermYears", e."BenefitCode", e."CoverBand"
         LIMIT "Take" OFFSET "Skip"
    )
    SELECT ARRAY(
        SELECT ROW(
            c."FirstAge", c."FirstSmoker", c."SecondAge", c."SecondSmoker",
            c."TermYears", c."BenefitCode", c."CoverBand", c."AnnualRate",
            -- Separate single and joint lookups keep every key column indexable, including NULLs.
            CASE
                WHEN "PreviousRateVersionId" IS NULL THEN NULL
                WHEN c."SecondAge" IS NULL THEN (
                    SELECT p."AnnualRate" FROM pas."Rate" p
                     WHERE p."RateVersionId" = "PreviousRateVersionId"
                       AND p."FirstAge" = c."FirstAge" AND p."FirstSmoker" = c."FirstSmoker"
                       AND p."SecondAge" IS NULL AND p."SecondSmoker" IS NULL
                       AND p."TermYears" = c."TermYears" AND p."BenefitCode" = c."BenefitCode"
                       AND p."CoverBand" = c."CoverBand"
                )
                ELSE (
                    SELECT p."AnnualRate" FROM pas."Rate" p
                     WHERE p."RateVersionId" = "PreviousRateVersionId"
                       AND p."FirstAge" = c."FirstAge" AND p."FirstSmoker" = c."FirstSmoker"
                       AND p."SecondAge" = c."SecondAge" AND p."SecondSmoker" = c."SecondSmoker"
                       AND p."TermYears" = c."TermYears" AND p."BenefitCode" = c."BenefitCode"
                       AND p."CoverBand" = c."CoverBand"
                )
            END
        )::pas.publication_rate_result
          FROM page c
    ), CASE WHEN "Age" IS NULL AND "Smoker" IS NULL AND term IS NULL AND benefit IS NULL AND band IS NULL
            THEN coalesce((SELECT v."RowCount" FROM pas."RateVersion" v WHERE v."RateVersionId" = candidate), 0)
            ELSE (SELECT count(*) FROM eligible) END
      INTO "Rows", "Total";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."PublicationRates_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."PublicationRates_f" TO pas_api;
