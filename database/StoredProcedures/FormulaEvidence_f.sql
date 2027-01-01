/*
 * Description: Fetch formula definitions and the versions with recorded premiums.
 * Parameters: ProductVersionId scopes both outputs or NULL for all products.
 *             FormulaVersionIds identifies the exact sides with successful simulation results.
 *             Formulas contains all definitions in scope including untested ones, newest first.
 *             Both arrays are empty on no match. The service decides submission eligibility.
 * Amendments:
 *   2026-12-31 PAS-64 Expose immutable definitions and simulation evidence to reviewers.
 */
CREATE PROCEDURE pas."FormulaEvidence_f"(
    IN "ProductVersionId" uuid,
    OUT "FormulaVersionIds" uuid[],
    OUT "Formulas" pas.formula_version_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    product_id ALIAS FOR "ProductVersionId";
BEGIN
    SELECT ARRAY(
        SELECT DISTINCT CASE WHEN r."IsProposed" THEN b."ProposedFormulaVersionId"
                             ELSE b."CurrentFormulaVersionId" END AS formula_id
          FROM pas."SimulationBatch" b
          JOIN pas."SimulationResult" r USING ("BatchId")
         WHERE (product_id IS NULL OR b."ProductVersionId" = product_id) AND r."FailureCode" IS NULL
         ORDER BY formula_id
    ) INTO "FormulaVersionIds";

    SELECT ARRAY(
        SELECT ROW(
            v."FormulaVersionId", v."ProductVersionId", v."PolicyFeeGbp", v."MinimumAnnualGbp", v."Rounding",
            ARRAY(
                SELECT ROW(b."BenefitCode", b."RateMultiplier", b."MedicalLoadingPercent",
                           b."OccupationalLoadingPercent", b."AnnualFeeGbp", b."MinimumAnnualGbp")::pas.formula_benefit
                  FROM pas."FormulaBenefit" b
                 WHERE b."FormulaVersionId" = v."FormulaVersionId"
                 ORDER BY b."BenefitCode"
            ),
            v."ChangedBy", v."DateModified"
        )::pas.formula_version_result
          FROM pas."FormulaVersion" v
         WHERE product_id IS NULL OR v."ProductVersionId" = product_id
         ORDER BY v."EventID" DESC
    ) INTO "Formulas";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."FormulaEvidence_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."FormulaEvidence_f" TO pas_api;
