/*
 * Description: Return the active profile with a distinct union of grants.
 * Amendments:
 *   PAS-24  Define the native PostgreSQL contract.
 *   Add the date, work item and reason for each future change.
 */
CREATE OR REPLACE PROCEDURE pas."Profile_f"(
    uid                 text,
    OUT "DisplayName"   text,
    OUT "Roles"         text[],
    OUT "Permissions"   text[],
    OUT "BrokerageId"   text
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
BEGIN
    SELECT p."DisplayName", p."Roles",
           ARRAY(
               SELECT DISTINCT grant_name
                 FROM pas."Role" r
                CROSS JOIN LATERAL unnest(r."Permissions") grant_name
                WHERE r."Name" = ANY(p."Roles")
                ORDER BY grant_name
           ),
           p."BrokerageID"
      INTO "DisplayName", "Roles", "Permissions", "BrokerageId"
      FROM pas."Profile" p
     WHERE p."UID" = uid
       AND p."Enabled";
END
$$;
