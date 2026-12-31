/*
 * Description: Return typed Approval rows in cursor order and close each cursor in the same call.
 * Amendments:
 *   2026-12-31 PAS-31 Keep all SQL inside PostgreSQL procedures.
 */
CREATE PROCEDURE pas."ApprovalRows_f"(
    IN approval_id uuid,
    OUT approvals pas.approvalrow_result[]
)
LANGUAGE plpgsql SECURITY INVOKER SET search_path = pg_catalog
AS $$
DECLARE
    approvals_cursor refcursor;
    approvals_row pas.approvalrow_result;
BEGIN
    CALL pas."Approval_f"(approval_id, approvals_cursor);

    approvals := '{}';
    LOOP
        FETCH approvals_cursor INTO approvals_row;
        EXIT WHEN NOT FOUND;
        approvals := array_append(approvals, approvals_row);
    END LOOP;
    CLOSE approvals_cursor;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."ApprovalRows_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ApprovalRows_f" TO pas_api;
