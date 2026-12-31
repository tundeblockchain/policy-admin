/*
 * Description: Return typed Customer rows in cursor order and close each cursor in the same call.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."CustomerRows_f"(
    IN customer_reference text,
    IN brokerage_id text,
    IN assigned_subject text,
    OUT customer pas.customerrow_result[],
    OUT addresses pas.addressrow_result[]
)
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog
AS $$
DECLARE
    customer_cursor refcursor;
    customer_row pas.customerrow_result;
    addresses_cursor refcursor;
    addresses_row pas.addressrow_result;
BEGIN
    CALL pas."Customer_f"(customer_reference, brokerage_id, assigned_subject, customer_cursor, addresses_cursor);

    customer := '{}';
    LOOP
        FETCH customer_cursor INTO customer_row;
        EXIT WHEN NOT FOUND;
        customer := array_append(customer, customer_row);
    END LOOP;
    CLOSE customer_cursor;

    addresses := '{}';
    LOOP
        FETCH addresses_cursor INTO addresses_row;
        EXIT WHEN NOT FOUND;
        addresses := array_append(addresses, addresses_row);
    END LOOP;
    CLOSE addresses_cursor;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."CustomerRows_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerRows_f" TO pas_api;
