/*
 * Description: Insert a role or archive and replace an existing revision.
 * Amendments:
 *   PAS-24  Define the native PostgreSQL contract.
 *   Add the date, work item and reason for each future change.
 */
CREATE OR REPLACE PROCEDURE pas."Role_u"(
    request_id          text,
    actor               text,
    operation           text,
    role_name           text,
    expected            bigint,
    grants              text[]
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
DECLARE
    e           bigint;
    prior       pas."Role";
    current_row pas."Role";
BEGIN
    PERFORM pg_advisory_xact_lock(24);

    IF grants IS NULL OR cardinality(grants) <> (
        SELECT count(DISTINCT g)
          FROM unnest(grants) g
         WHERE g ~ '[^[:space:]]' AND g = btrim(g)
    ) THEN
        RAISE EXCEPTION 'Invalid grants' USING ERRCODE = '23514';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor, 'role.' || operation)
    RETURNING "EventID" INTO e;

    IF operation = 'insert' THEN
        IF expected IS NOT NULL THEN
            RAISE EXCEPTION 'Insert cannot have an expected revision';
        END IF;

        INSERT INTO pas."Role" (
            "Name", "Permissions", "Revision", "EventID", "ChangedBy", "DateModified"
        )
        VALUES (role_name, grants, e, e, actor, transaction_timestamp())
        RETURNING * INTO current_row;
    ELSIF operation = 'update' THEN
        SELECT * INTO STRICT prior
          FROM pas."Role"
         WHERE "Name" = role_name
           FOR UPDATE;

        IF prior."Revision" IS DISTINCT FROM expected THEN
            RAISE EXCEPTION 'Stale revision';
        END IF;

        INSERT INTO pas."Role_A"
        SELECT prior.*, e;

        UPDATE pas."Role"
           SET "Permissions"  = grants,
               "Revision"     = e,
               "EventID"      = e,
               "ChangedBy"    = actor,
               "DateModified" = transaction_timestamp()
         WHERE "Name" = role_name
        RETURNING * INTO current_row;
    ELSE
        RAISE EXCEPTION 'Invalid write operation';
    END IF;

    CALL pas."Audit_i"(e, 'role:' || role_name, 'Permissions',
        prior."Permissions"::text, current_row."Permissions"::text);
END
$$;
