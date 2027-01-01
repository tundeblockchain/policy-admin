/*
 * Description: Fetch formula publication attempts, most recent submission first.
 * Parameters: ProductVersionId scopes the lookup or NULL for all. Rows contains typed
 *             attempts with the immutable author and latest event revision, or an empty array.
 * Amendments:
 *   2026-12-31 PAS-64 Add product-scoped review and timeline lookup.
 */
CREATE PROCEDURE pas."FormulaPublication_f"(
    IN "ProductVersionId" uuid,
    OUT "Rows" pas.formula_publication_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    product_id ALIAS FOR "ProductVersionId";
BEGIN
    SELECT ARRAY(
        SELECT ROW(
            a."Id", f."ProductVersionId", a."FormulaVersionId", a."EffectiveFrom", a."EffectiveTo",
            a."Status", a."MakerUid", a."Maker", a."Checker", a."Reason", f."ChangedBy",
            a."ChangedBy", a."DateModified", a."EventID"
        )::pas.formula_publication_result
          FROM pas."FormulaPublication" a
          JOIN pas."FormulaVersion" f USING ("FormulaVersionId")
         WHERE product_id IS NULL OR f."ProductVersionId" = product_id
         ORDER BY a."SubmittedEventID" DESC, a."Id"
    ) INTO "Rows";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."FormulaPublication_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."FormulaPublication_f" TO pas_api;
