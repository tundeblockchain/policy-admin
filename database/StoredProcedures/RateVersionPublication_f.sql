/*
 * Description: List version identifiers, dates, statuses and row counts in matching event order.
 *              No inputs. Empty arrays indicate no imports. Infinity denotes an open end.
 * Amendments:
 *   PAS-37  Initial typed contract.
 *   PAS-33 / PAS-37  Project latest publication status and interval over the immutable draft.
 */
CREATE OR REPLACE PROCEDURE pas."RateVersion_f"(
    OUT "RateVersionIds" uuid[],
    OUT "ProductVersionIds" uuid[],
    OUT "EffectiveFroms" date[],
    OUT "EffectiveTos" date[],
    OUT "Statuses" text[],
    OUT "RowCounts" integer[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    SELECT coalesce(array_agg(v."RateVersionId" ORDER BY v."EventID" DESC), '{}'),
           coalesce(array_agg(v."ProductVersionId" ORDER BY v."EventID" DESC), '{}'),
           coalesce(array_agg(v."EffectiveFrom" ORDER BY v."EventID" DESC), '{}'),
           coalesce(array_agg(coalesce(CASE WHEN a."Id" IS NULL THEN v."EffectiveTo"
                                             ELSE a."EffectiveTo" END, 'infinity'::date) ORDER BY v."EventID" DESC), '{}'),
           coalesce(array_agg(coalesce(a."Status", v."Status") ORDER BY v."EventID" DESC), '{}'),
           coalesce(array_agg(v."RowCount" ORDER BY v."EventID" DESC), '{}')
      INTO "RateVersionIds", "ProductVersionIds", "EffectiveFroms", "EffectiveTos", "Statuses", "RowCounts"
      FROM pas."RateVersion" v
      LEFT JOIN LATERAL (
          SELECT x."Id", x."Status", x."EffectiveTo"
            FROM pas."Publication" x
           WHERE x."RateVersionId" = v."RateVersionId"
           ORDER BY x."SubmittedEventID" DESC
           FETCH FIRST ROW ONLY
      ) a ON true;
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."RateVersion_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."RateVersion_f" TO pas_api;
