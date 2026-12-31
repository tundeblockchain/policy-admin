/*
 * Description: Return typed AuthorityLimit rows in cursor order and close each cursor in the same call.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."AuthorityLimitRows_f"(
    OUT limits pas.authoritylimit_result[]
)
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog
AS $$
DECLARE
    limits_cursor refcursor;
    limits_row pas.authoritylimit_result;
BEGIN
    CALL pas."AuthorityLimit_f"(limits_cursor);

    limits := '{}';
    LOOP
        FETCH limits_cursor INTO limits_row;
        EXIT WHEN NOT FOUND;
        limits := array_append(limits, limits_row);
    END LOOP;
    CLOSE limits_cursor;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."AuthorityLimitRows_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."AuthorityLimitRows_f" TO pas_api;
