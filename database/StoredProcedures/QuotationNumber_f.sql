/*
 * Description: Allocate Number for the service to format as a permanent quote reference.
 * Amendments:
 *   2026-12-31 PAS-22 Initial quotation contract.
 */
CREATE PROCEDURE pas."QuotationNumber_f"(
    OUT "Number" bigint
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    "Number" := nextval('pas."QuotationNumber"');
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."QuotationNumber_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."QuotationNumber_f" TO pas_api;
