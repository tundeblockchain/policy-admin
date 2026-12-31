/*
 * Description: Return typed CustomerMerge rows in cursor order and close each cursor in the same call.
 * Amendments:
 *   2026-12-31 PAS-30 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."CustomerMergeRows_f"(
    IN refs text[],
    IN proposal_id bigint,
    OUT proposals pas.mergerow_result[],
    OUT customers pas.mergecustomer_result[]
)
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog
AS $$
DECLARE
    proposals_cursor refcursor;
    proposals_row pas.mergerow_result;
    customers_cursor refcursor;
    customers_row pas.mergecustomer_result;
BEGIN
    CALL pas."CustomerMerge_f"(refs, proposal_id, proposals_cursor, customers_cursor);

    proposals := '{}';
    LOOP
        FETCH proposals_cursor INTO proposals_row;
        EXIT WHEN NOT FOUND;
        proposals := array_append(proposals, proposals_row);
    END LOOP;
    CLOSE proposals_cursor;

    customers := '{}';
    LOOP
        FETCH customers_cursor INTO customers_row;
        EXIT WHEN NOT FOUND;
        customers := array_append(customers, customers_row);
    END LOOP;
    CLOSE customers_cursor;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."CustomerMergeRows_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerMergeRows_f" TO pas_api;
