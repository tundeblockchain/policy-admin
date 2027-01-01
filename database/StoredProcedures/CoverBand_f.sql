/*
 * Description: Return ordered limits for all configured products in one typed result.
 * Amendments:
 *   2026-12-31 PAS-22 Initial quotation contract.
 */
CREATE PROCEDURE pas."CoverBand_f"(
    OUT "Bands" pas.cover_band_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    "Bands" := ARRAY(
        SELECT ROW(b."ProductVersionId", b."UpperLimits")::pas.cover_band_result
          FROM pas."CoverBand" b ORDER BY b."ProductVersionId"
    );
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."CoverBand_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CoverBand_f" TO pas_api;
