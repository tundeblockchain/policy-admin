/*
 * Description: Open typed user and role cursors for the calling transaction.
 * Amendments:
 *   PAS-24  Define the native PostgreSQL contract.
 *   Add the date, work item and reason for each future change.
 */
CREATE OR REPLACE PROCEDURE pas."Access_f"(
    OUT users           refcursor,
    OUT roles           refcursor
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
BEGIN
    users := 'access_users';
    roles := 'access_roles';

    OPEN users FOR
        SELECT p."UID"                    AS "Uid",
               coalesce(p."Username", '') AS "Username",
               p."DisplayName",
               p."Roles",
               p."BrokerageID"            AS "BrokerageId",
               p."Enabled"                AS "Active",
               p."Revision"
          FROM pas."Profile" p
         ORDER BY p."UID";

    OPEN roles FOR
        SELECT r."Name", r."Permissions", r."Revision"
          FROM pas."Role" r
         ORDER BY r."Name";
END
$$;
