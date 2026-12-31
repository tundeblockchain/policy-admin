/*
 * Description: Acquire the Access transaction lock used by concurrent writers.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."LockAccess"()
LANGUAGE sql SECURITY INVOKER SET search_path = pg_catalog
AS $$
    SELECT pg_advisory_xact_lock(24);
$$;
REVOKE EXECUTE ON PROCEDURE pas."LockAccess" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."LockAccess" TO pas_api;
