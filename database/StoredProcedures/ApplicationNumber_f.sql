/*
 * Description: Allocate the next application number for service-side formatting.
 * Parameters: Number returns a unique sequence value. Gaps on rollback are expected.
 * Amendments:
 *   2027-01-01 PAS-23 / PAS-25 Initial quote history contract.
 */
CREATE PROCEDURE pas."ApplicationNumber_f"(
    OUT "Number" bigint
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    "Number" := nextval('pas."ApplicationNumber"');
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."ApplicationNumber_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ApplicationNumber_f" TO pas_api;
