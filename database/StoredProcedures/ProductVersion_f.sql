/*
 * Description: Return Versions, the complete ordered snapshot list or an empty array.
 * Amendments:
 *   PAS-33  Initial typed contract.
 */
CREATE PROCEDURE pas."ProductVersion_f"(
    OUT "Versions" pas.product_version_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    SELECT ARRAY(
        SELECT ROW(
            p."ProductVersionId",
            p."EffectiveFrom",
            p."EffectiveTo",
            p."Status",
            p."MinimumEntryAge",
            p."MaximumEntryAge",
            p."MaximumExpiryAge",
            p."MinimumTermYears",
            p."MaximumTermYears",
            p."MinimumCoverGbp",
            p."MaximumCoverGbp",
            p."AllowSingle",
            p."AllowJointFirstDeath",
            p."AllowAccelerated",
            p."AllowAdditional",
            p."MinimumCriticalIllnessGbp",
            p."MaximumCriticalIllnessGbp",
            p."RatePrecision",
            p."AllowZeroRates",
            p."CoverBands",
            p."ChangedBy",
            p."DateModified"
        )::pas.product_version_result
          FROM pas."ProductVersion" p
         ORDER BY p."EffectiveFrom" DESC, p."DateModified" DESC, p."ProductVersionId"
    ) INTO "Versions";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."ProductVersion_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ProductVersion_f" TO pas_api;
