/*
 * Description: Archive and remove a profile at the expected revision.
 * Amendments:
 *   PAS-24  Define the native PostgreSQL contract.
 *   Archive authority overrides under the profile deletion event.
 */
CREATE OR REPLACE PROCEDURE pas."Profile_d"(
    request_id          text,
    actor               text,
    uid                 text,
    expected            bigint
)
LANGUAGE plpgsql
SET search_path = pg_catalog
AS $$
DECLARE
    e           bigint;
    prior       pas."Profile";
BEGIN
    PERFORM pg_advisory_xact_lock(24);

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor, 'delete')
    RETURNING "EventID" INTO e;

    SELECT * INTO STRICT prior
      FROM pas."Profile"
     WHERE "UID" = uid
       FOR UPDATE;

    IF prior."Revision" IS DISTINCT FROM expected THEN
        RAISE EXCEPTION 'Stale revision';
    END IF;

    INSERT INTO pas."Profile_A" (
        "UID", "DisplayName", "Roles", "Permissions", "BrokerageID", "Enabled",
        "Revision", "EventID", "ChangedBy", "DateModified", "Username", "ReplacedBy"
    )
    SELECT prior.*, e;

    WITH removed AS (
        DELETE FROM pas."AuthorityLimit" WHERE "Uid" = uid RETURNING *
    )
    INSERT INTO pas."AuthorityLimit_A" SELECT removed.*, e FROM removed;

    DELETE FROM pas."Profile" WHERE "UID" = uid;

    CALL pas."Audit_i"(e, uid, 'DisplayName',
        prior."DisplayName", NULL);
    CALL pas."Audit_i"(e, uid, 'Roles',
        prior."Roles"::text, NULL);
    CALL pas."Audit_i"(e, uid, 'Permissions',
        prior."Permissions"::text, NULL);
    CALL pas."Audit_i"(e, uid, 'BrokerageID',
        prior."BrokerageID", NULL);
    CALL pas."Audit_i"(e, uid, 'Enabled',
        prior."Enabled"::text, NULL);
END
$$;
