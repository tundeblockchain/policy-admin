/*
 * Description: Open typed approval rows for a single ID or the entire demo queue.
 * Parameters: approval_id filters one request or NULL for all. Fetch approvals in the same transaction.
 * Amendments:
 *   PAS-27  Initial approval queue.
 *   PAS-62  Return the latest reason and change metadata after the optimistic revision.
 */
CREATE PROCEDURE pas."Approval_f"(
    IN  approval_id uuid,
    OUT approvals   refcursor
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    approvals := 'approval_rows';
    OPEN approvals FOR
        SELECT a."Id", a."Transaction", a."Description", a."Amount", a."Status",
               a."MakerUid", a."Maker", a."Checker", a."EventID" AS "Revision",
               a."Reason", a."ChangedBy", a."DateModified"
          FROM pas."Approval" a
         WHERE approval_id IS NULL OR a."Id" = approval_id
         ORDER BY a."EventID" DESC;
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."Approval_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Approval_f" TO pas_api;
