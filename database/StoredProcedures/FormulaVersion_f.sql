/*
 * Description: Read a product's immutable formula versions.
 * Parameters: ProductVersionId scopes the lookup. Versions returns latest first, or an empty array.
 * Amendments:
 *   PAS-38  Initial typed simulation contract.
 */
CREATE PROCEDURE pas."FormulaVersion_f"(
    IN "ProductVersionId" uuid,
    OUT "Versions" pas.formula_version_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    product_id ALIAS FOR "ProductVersionId";
BEGIN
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
         WHERE v."ProductVersionId" = product_id
         ORDER BY v."EventID" DESC
    ) INTO "Versions";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."FormulaVersion_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."FormulaVersion_f" TO pas_api;
