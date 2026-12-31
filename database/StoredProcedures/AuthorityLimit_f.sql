/*
 * Description: Open the current per-user limits with their event revisions for the caller's transaction.
 * Amendments:
 *   Initial authority administration release.
 */
CREATE PROCEDURE pas."AuthorityLimit_f"(OUT limits refcursor)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    limits := 'authority_limits';
    OPEN limits FOR
        SELECT "Uid", "Underwriting", "Claims", "EventID" AS "Revision"
          FROM pas."AuthorityLimit";
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."AuthorityLimit_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."AuthorityLimit_f" TO pas_api;
