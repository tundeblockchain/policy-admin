/*
 * Description: Append a complete synthetic simulation batch under one event. No output.
 * Parameters: BatchId identifies the run. ProductVersionId owns both current and proposed
 *             formula and rate version IDs. Scenarios and Covers capture the inputs.
 *             Results contains both sides for each scenario. Benefits contains successful
 *             breakdowns. All values come from the service. ChangedBy is the verified actor.
 * Amendments:
 *   PAS-38  Initial typed simulation contract.
 */
CREATE PROCEDURE pas."SimulationBatch_u"(
    IN "BatchId" uuid,
    IN "ProductVersionId" uuid,
    IN "CurrentFormulaVersionId" uuid,
    IN "CurrentRateVersionId" uuid,
    IN "ProposedFormulaVersionId" uuid,
    IN "ProposedRateVersionId" uuid,
    IN "Scenarios" pas.simulation_scenario[],
    IN "Covers" pas.simulation_cover[],
    IN "Results" pas.simulation_result[],
    IN "Benefits" pas.simulation_benefit[],
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    batch_id ALIAS FOR "BatchId";
    product_id ALIAS FOR "ProductVersionId";
    event_id bigint;
    record_key text := 'simulation-batch:' || batch_id;
    comparison_sides CONSTANT integer := 2;
BEGIN
    IF coalesce(cardinality("Scenarios"), 0) = 0 OR "Benefits" IS NULL OR
       cardinality("Results") IS DISTINCT FROM comparison_sides * cardinality("Scenarios") THEN
        RAISE EXCEPTION 'Incomplete scenario pairs' USING ERRCODE = '23514';
    END IF;

    -- Each immutable reference must already exist under the batch product.
    IF EXISTS (
        SELECT FROM (VALUES ("CurrentFormulaVersionId", "CurrentRateVersionId"),
                            ("ProposedFormulaVersionId", "ProposedRateVersionId")) v(formula_id, rate_id)
          LEFT JOIN pas."FormulaVersion" f
            ON f."FormulaVersionId" = v.formula_id AND f."ProductVersionId" = product_id
          LEFT JOIN pas."RateVersion" r
            ON r."RateVersionId" = v.rate_id AND r."ProductVersionId" = product_id
         WHERE f."FormulaVersionId" IS NULL OR r."RateVersionId" IS NULL
    ) THEN
        RAISE EXCEPTION 'Cross-product simulation reference' USING ERRCODE = '23503';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key, "ChangedBy", 'simulation.batch.create')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."SimulationBatch" (
        "BatchId", "ProductVersionId", "CurrentFormulaVersionId", "CurrentRateVersionId",
        "ProposedFormulaVersionId", "ProposedRateVersionId", "EventID", "ChangedBy", "DateModified"
    ) VALUES (
        batch_id, product_id, "CurrentFormulaVersionId", "CurrentRateVersionId",
        "ProposedFormulaVersionId", "ProposedRateVersionId", event_id, "ChangedBy", transaction_timestamp()
    );

    INSERT INTO pas."SimulationScenario" (
        "BatchId", "ScenarioId", "ProposedStartDate", "FirstAge", "FirstSmoker", "SecondAge", "SecondSmoker",
        "TermYears", "Frequency", "ChangedBy", "DateModified"
    )
    SELECT batch_id, s.*, "ChangedBy", transaction_timestamp() FROM unnest("Scenarios") s;

    INSERT INTO pas."SimulationCover" (
        "BatchId", "ScenarioId", "BenefitCode", "CoverBand", "CoverGbp", "ChangedBy", "DateModified"
    )
    SELECT batch_id, c.*, "ChangedBy", transaction_timestamp() FROM unnest("Covers") c;

    INSERT INTO pas."SimulationResult" (
        "BatchId", "ScenarioId", "IsProposed", "FailureCode", "PolicyMinimumAdjustmentGbp", "AnnualGbp",
        "RegularInstalmentGbp", "LastInstalmentGbp", "ChangedBy", "DateModified"
    )
    SELECT batch_id, r.*, "ChangedBy", transaction_timestamp() FROM unnest("Results") r;

    INSERT INTO pas."SimulationBenefit" (
        "BatchId", "ScenarioId", "IsProposed", "BenefitCode", "AnnualRate", "BaseGbp",
        "MedicalLoadingGbp", "OccupationalLoadingGbp", "FeeGbp", "MinimumAdjustmentGbp",
        "TotalGbp", "ChangedBy", "DateModified"
    )
    SELECT batch_id, b.*, "ChangedBy", transaction_timestamp() FROM unnest("Benefits") b;

    -- Each successful side must have precisely one breakdown per input cover.
    IF EXISTS (
        SELECT FROM pas."SimulationResult" r
        LEFT JOIN pas."SimulationCover" c USING ("BatchId", "ScenarioId")
        LEFT JOIN pas."SimulationBenefit" b USING ("BatchId", "ScenarioId", "IsProposed", "BenefitCode")
        WHERE r."BatchId" = batch_id AND (c."BenefitCode" IS NULL
            OR (r."FailureCode" IS NULL) <> (b."BenefitCode" IS NOT NULL))
    ) THEN
        RAISE EXCEPTION 'Incomplete or inconsistent benefit breakdown' USING ERRCODE = '23514';
    END IF;

    CALL pas."Audit_i"(event_id, record_key, 'ProductVersionId', NULL, product_id::text);
    CALL pas."Audit_i"(event_id, record_key, 'CurrentFormulaVersionId', NULL, "CurrentFormulaVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'CurrentRateVersionId', NULL, "CurrentRateVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'ProposedFormulaVersionId', NULL, "ProposedFormulaVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'ProposedRateVersionId', NULL, "ProposedRateVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'ScenarioCount', NULL, cardinality("Scenarios")::text);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."SimulationBatch_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."SimulationBatch_u" TO pas_api;
