/*
 * Description: Acquire the AccessShared transaction lock used by concurrent writers.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."LockAccessShared"()
LANGUAGE sql SECURITY INVOKER SET search_path = pg_catalog
AS $$
    SELECT pg_advisory_xact_lock_shared(24);
$$;
REVOKE EXECUTE ON PROCEDURE pas."LockAccessShared" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."LockAccessShared" TO pas_api;
