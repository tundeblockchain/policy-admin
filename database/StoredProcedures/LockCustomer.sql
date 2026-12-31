/*
 * Description: Acquire the Customer transaction lock used by concurrent writers.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."LockCustomer"(IN reference text)
LANGUAGE sql SECURITY INVOKER SET search_path = pg_catalog
AS $$
    SELECT pg_advisory_xact_lock(28, hashtext(reference));
$$;
REVOKE EXECUTE ON PROCEDURE pas."LockCustomer" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."LockCustomer" TO pas_api;
