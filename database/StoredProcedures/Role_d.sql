/*
 * Description: Archive and remove a role at the expected revision.
 * Amendments:
 *   PAS-24  Define the native PostgreSQL contract.
 *   Add the date, work item and reason for each future change.
 */
CREATE OR REPLACE PROCEDURE pas."Role_d"(
    request_id          text,
    actor               text,
    role_name           text,
    expected            bigint
)
LANGUAGE plpgsql
SET search_path = pg_catalog
AS $$
DECLARE
    e           bigint;
    prior       pas."Role";
BEGIN
    PERFORM pg_advisory_xact_lock(24);

    SELECT * INTO STRICT prior
      FROM pas."Role"
     WHERE "Name" = role_name
       FOR UPDATE;

    IF prior."Revision" IS DISTINCT FROM expected THEN
        RAISE EXCEPTION 'Stale revision';
    END IF;

    IF EXISTS (SELECT FROM pas."Profile" p WHERE role_name = ANY(p."Roles")) THEN
        RAISE EXCEPTION 'Role still assigned' USING ERRCODE = '23503';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor, 'role.delete')
    RETURNING "EventID" INTO e;

    INSERT INTO pas."Role_A"
    SELECT prior.*, e;

    DELETE FROM pas."Role" WHERE "Name" = role_name;

    CALL pas."Audit_i"(e, 'role:' || role_name, 'Permissions',
        prior."Permissions"::text, NULL);
END
$$;
