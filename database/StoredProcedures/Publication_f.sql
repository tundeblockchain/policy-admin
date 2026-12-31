/*
 * Description: Fetch submitted requests with original snapshot creators.
 * Parameters: Rows is ordered by most recent event. RateVersionIds and Creators pair by index
 *             for every import, including unsubmitted drafts. No inputs. Empty sets return empty arrays.
 * Amendments:
 *   PAS-33 / PAS-37  Add typed publication history and creator lookup.
 */
CREATE PROCEDURE pas."Publication_f"(
    OUT "Rows" pas.publication_result[],
    OUT "RateVersionIds" uuid[],
    OUT "Creators" text[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    SELECT ARRAY(
        SELECT ROW(
            a."Id", a."ProductVersionId", a."RateVersionId", a."Status",
            a."MakerUid", a."Maker", a."Checker", a."EventID", a."Reason",
            a."ChangedBy", a."DateModified", coalesce(r."ChangedBy", p."ChangedBy")
        )::pas.publication_result
          FROM pas."Publication" a
          JOIN pas."ProductVersion" p USING ("ProductVersionId")
          LEFT JOIN pas."RateVersion" r ON r."RateVersionId" = a."RateVersionId"
         ORDER BY a."EventID" DESC, a."Id"
    ) INTO "Rows";

    SELECT coalesce(array_agg(r."RateVersionId" ORDER BY r."EventID"), '{}'),
           coalesce(array_agg(r."ChangedBy" ORDER BY r."EventID"), '{}')
      INTO "RateVersionIds", "Creators"
      FROM pas."RateVersion" r;
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."Publication_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Publication_f" TO pas_api;
