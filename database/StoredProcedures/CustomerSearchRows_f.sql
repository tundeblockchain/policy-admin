/*
 * Description: Return typed CustomerSearch rows in cursor order and close each cursor in the same call.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."CustomerSearchRows_f"(
    IN search_text text,
    IN brokerage_id text,
    IN assigned_subject text,
    OUT customers pas.customersummary_result[]
)
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog
AS $$
DECLARE
    customers_cursor refcursor;
    customers_row pas.customersummary_result;
BEGIN
    CALL pas."CustomerSearch_f"(search_text, brokerage_id, assigned_subject, customers_cursor);

    customers := '{}';
    LOOP
        FETCH customers_cursor INTO customers_row;
        EXIT WHEN NOT FOUND;
        customers := array_append(customers, customers_row);
    END LOOP;
    CLOSE customers_cursor;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."CustomerSearchRows_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerSearchRows_f" TO pas_api;
