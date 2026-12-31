/*
 * Description: Fetch batch summaries or one complete comparison for a product.
 * Parameters: ProductVersionId scopes every read. A null BatchId returns only Batches, latest first.
 *             A matching BatchId also returns Scenarios, Covers, Results and Benefits.
 *             Empty collections are typed arrays. Link child rows by ScenarioId, IsProposed and BenefitCode.
 * Amendments:
 *   PAS-38  Initial typed simulation contract.
 */
CREATE PROCEDURE pas."SimulationBatch_f"(
    IN "ProductVersionId" uuid,
    IN "BatchId" uuid,
    OUT "Batches" pas.simulation_batch_result[],
    OUT "Scenarios" pas.simulation_scenario[],
    OUT "Covers" pas.simulation_cover[],
    OUT "Results" pas.simulation_result[],
    OUT "Benefits" pas.simulation_benefit[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    product_id ALIAS FOR "ProductVersionId";
    batch_id ALIAS FOR "BatchId";
BEGIN
    SELECT ARRAY(
        SELECT ROW(
            a."BatchId", a."ProductVersionId", a."CurrentFormulaVersionId", a."CurrentRateVersionId",
            a."ProposedFormulaVersionId", a."ProposedRateVersionId", a."ChangedBy", a."DateModified"
        )::pas.simulation_batch_result
          FROM pas."SimulationBatch" a
         WHERE a."ProductVersionId" = product_id AND (batch_id IS NULL OR a."BatchId" = batch_id)
         ORDER BY a."EventID" DESC
    ) INTO "Batches";

    IF batch_id IS NULL OR cardinality("Batches") = 0 THEN
        "Scenarios" := '{}';
        "Covers" := '{}';
        "Results" := '{}';
        "Benefits" := '{}';
        RETURN;
    END IF;

    SELECT ARRAY(
        SELECT ROW(
            s."ScenarioId", s."ProposedStartDate", s."FirstAge", s."FirstSmoker",
            s."SecondAge", s."SecondSmoker", s."TermYears", s."Frequency"
        )::pas.simulation_scenario
          FROM pas."SimulationScenario" s
         WHERE s."BatchId" = batch_id
         ORDER BY s."ScenarioId"
    ) INTO "Scenarios";

    SELECT ARRAY(
        SELECT ROW(c."ScenarioId", c."BenefitCode", c."CoverBand", c."CoverGbp")::pas.simulation_cover
          FROM pas."SimulationCover" c
         WHERE c."BatchId" = batch_id
         ORDER BY c."ScenarioId", c."BenefitCode"
    ) INTO "Covers";

    SELECT ARRAY(
        SELECT ROW(
            r."ScenarioId", r."IsProposed", r."FailureCode", r."PolicyMinimumAdjustmentGbp",
            r."AnnualGbp", r."RegularInstalmentGbp", r."LastInstalmentGbp"
        )::pas.simulation_result
          FROM pas."SimulationResult" r
         WHERE r."BatchId" = batch_id
         ORDER BY r."ScenarioId", r."IsProposed"
    ) INTO "Results";

    SELECT ARRAY(
        SELECT ROW(
            b."ScenarioId", b."IsProposed", b."BenefitCode", b."AnnualRate", b."BaseGbp", b."MedicalLoadingGbp",
            b."OccupationalLoadingGbp", b."FeeGbp", b."MinimumAdjustmentGbp", b."TotalGbp"
        )::pas.simulation_benefit
          FROM pas."SimulationBenefit" b
         WHERE b."BatchId" = batch_id
         ORDER BY b."ScenarioId", b."IsProposed", b."BenefitCode"
    ) INTO "Benefits";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."SimulationBatch_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."SimulationBatch_f" TO pas_api;
