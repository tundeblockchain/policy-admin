/*
 * Description: Look up a batch of exact rate keys on one immutable grid.
 * Parameters: RateVersionId selects the grid. Keys are canonical single or joint rate keys.
 *             Rates returns one row per input, in input order. Missing matches have NULL AnnualRate.
 * Amendments:
 *   PAS-38  Initial typed simulation contract.
 */
CREATE PROCEDURE pas."SimulationRate_f"(
    IN "RateVersionId" uuid,
    IN "Keys" pas.simulation_rate_key[],
    OUT "Rates" pas.simulation_rate_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    rate_id ALIAS FOR "RateVersionId";
BEGIN
    SELECT ARRAY(
        -- Separate lookup paths let the existing unique index match both nullable columns.
        SELECT ROW(CASE
            WHEN k."SecondAge" IS NULL AND k."SecondSmoker" IS NULL THEN (
                SELECT r."AnnualRate"
                  FROM pas."Rate" r
                 WHERE r."RateVersionId" = rate_id
                   AND r."FirstAge" = k."FirstAge" AND r."FirstSmoker" = k."FirstSmoker"
                   AND r."SecondAge" IS NULL AND r."SecondSmoker" IS NULL
                   AND r."TermYears" = k."TermYears"
                   AND r."BenefitCode" = k."BenefitCode" AND r."CoverBand" = k."CoverBand"
            )
            ELSE (
                SELECT r."AnnualRate"
                  FROM pas."Rate" r
                 WHERE r."RateVersionId" = rate_id
                   AND r."FirstAge" = k."FirstAge" AND r."FirstSmoker" = k."FirstSmoker"
                   AND r."SecondAge" = k."SecondAge" AND r."SecondSmoker" = k."SecondSmoker"
                   AND r."TermYears" = k."TermYears"
                   AND r."BenefitCode" = k."BenefitCode" AND r."CoverBand" = k."CoverBand"
            )
        END)::pas.simulation_rate_result
          FROM unnest("Keys") WITH ORDINALITY k
         ORDER BY k.ordinality
    ) INTO "Rates";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."SimulationRate_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."SimulationRate_f" TO pas_api;
