/*
 * Description: Fetch one role and its current revision.
 * Amendments:
 *   PAS-24  Define the native PostgreSQL contract.
 *   Add the date, work item and reason for each future change.
 */
CREATE OR REPLACE PROCEDURE pas."Role_f"(
    role_name           text,
    OUT "Name"          text,
    OUT "Permissions"   text[],
    OUT "Revision"      bigint
)
LANGUAGE sql
SET search_path = pg_catalog
AS $$
    SELECT r."Name", r."Permissions", r."Revision"
      FROM pas."Role" r
     WHERE r."Name" = role_name;
$$;
