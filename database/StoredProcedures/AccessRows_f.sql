/*
 * Description: Return typed Access rows in cursor order and close each cursor in the same call.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."AccessRows_f"(
    OUT users pas.manageduser_result[],
    OUT roles pas.managedrole_result[]
)
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog
AS $$
DECLARE
    users_cursor refcursor;
    users_row pas.manageduser_result;
    roles_cursor refcursor;
    roles_row pas.managedrole_result;
BEGIN
    CALL pas."Access_f"(users_cursor, roles_cursor);

    users := '{}';
    LOOP
        FETCH users_cursor INTO users_row;
        EXIT WHEN NOT FOUND;
        users := array_append(users, users_row);
    END LOOP;
    CLOSE users_cursor;

    roles := '{}';
    LOOP
        FETCH roles_cursor INTO roles_row;
        EXIT WHEN NOT FOUND;
        roles := array_append(roles, roles_row);
    END LOOP;
    CLOSE roles_cursor;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."AccessRows_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."AccessRows_f" TO pas_api;
