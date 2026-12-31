/*
 * Description: List version identifiers, dates, statuses and row counts in matching event order.
 *              No inputs. Empty arrays indicate no imports. Infinity denotes an open end.
 * Amendments:
 *   PAS-37  Initial typed contract.
 */
CREATE PROCEDURE pas."RateVersion_f"(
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
           coalesce(array_agg(coalesce(v."EffectiveTo", 'infinity'::date) ORDER BY v."EventID" DESC), '{}'),
           coalesce(array_agg(v."Status" ORDER BY v."EventID" DESC), '{}'),
           coalesce(array_agg(v."RowCount" ORDER BY v."EventID" DESC), '{}')
      INTO "RateVersionIds", "ProductVersionIds", "EffectiveFroms", "EffectiveTos", "Statuses", "RowCounts"
      FROM pas."RateVersion" v;
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."RateVersion_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."RateVersion_f" TO pas_api;
