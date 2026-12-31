/*
 * Description: Return typed CustomerRelationship rows in cursor order and close each cursor in the same call.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."CustomerRelationshipRows_f"(
    IN customer_reference text,
    IN brokerage_id text,
    IN assigned_subject text,
    OUT source_visible boolean,
    OUT relationships pas.customerrelationship_result[]
)
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog
AS $$
DECLARE
    relationships_cursor refcursor;
    relationships_row pas.customerrelationship_result;
BEGIN
    CALL pas."CustomerRelationship_f"(customer_reference, brokerage_id, assigned_subject, source_visible, relationships_cursor);

    relationships := '{}';
    LOOP
        FETCH relationships_cursor INTO relationships_row;
        EXIT WHEN NOT FOUND;
        relationships := array_append(relationships, relationships_row);
    END LOOP;
    CLOSE relationships_cursor;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."CustomerRelationshipRows_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerRelationshipRows_f" TO pas_api;
