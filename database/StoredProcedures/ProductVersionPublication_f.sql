/*
 * Description: Return Versions, the complete ordered snapshot list or an empty array.
 * Amendments:
 *   PAS-33  Initial typed contract.
 *   PAS-33 / PAS-37  Project latest publication status and interval over the immutable draft.
 */
CREATE OR REPLACE PROCEDURE pas."ProductVersion_f"(
    OUT "Versions" pas.product_version_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    SELECT ARRAY(
        SELECT ROW(
            p."ProductVersionId",
            p."EffectiveFrom",
            CASE WHEN a."Id" IS NULL THEN p."EffectiveTo" ELSE a."EffectiveTo" END,
            coalesce(a."Status", p."Status"),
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
          LEFT JOIN LATERAL (
              SELECT x."Id", x."Status", x."EffectiveTo"
                FROM pas."Publication" x
               WHERE x."ProductVersionId" = p."ProductVersionId" AND x."RateVersionId" IS NULL
               ORDER BY x."SubmittedEventID" DESC
               FETCH FIRST ROW ONLY
          ) a ON true
         ORDER BY p."EffectiveFrom" DESC, p."DateModified" DESC, p."ProductVersionId"
    ) INTO "Versions";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."ProductVersion_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ProductVersion_f" TO pas_api;
