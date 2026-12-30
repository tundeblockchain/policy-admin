/*
 * Description: Allocate a unique number for a permanent customer reference.
 * Amendments:
 *   PAS-28  Initial typed customer contract.
 */
CREATE PROCEDURE pas."CustomerNumber_f"(
    OUT allocated_number bigint
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
BEGIN
    allocated_number := nextval('pas."CustomerNumber"');
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerNumber_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerNumber_f" TO pas_api;
