/*
 * Description: Return typed CustomerMatches rows in cursor order and close each cursor in the same call.
 * Amendments:
 *   2026-12-31 PAS-30 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."CustomerMatchesRows_f"(
    IN brokerage_id text,
    IN assigned_subject text,
    IN birth_date date,
    IN effective_date date,
    IN address_use text,
    OUT candidates pas.matchcandidate_result[]
)
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog
AS $$
DECLARE
    candidates_cursor refcursor;
    candidates_row pas.matchcandidate_result;
BEGIN
    CALL pas."CustomerMatches_f"(brokerage_id, assigned_subject, birth_date, effective_date, address_use, candidates_cursor);

    candidates := '{}';
    LOOP
        FETCH candidates_cursor INTO candidates_row;
        EXIT WHEN NOT FOUND;
        candidates := array_append(candidates, candidates_row);
    END LOOP;
    CLOSE candidates_cursor;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."CustomerMatchesRows_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerMatchesRows_f" TO pas_api;
