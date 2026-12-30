/*
 * Description: Replace role assignments and activation state at the expected profile revision.
 * Amendments:
 *   PAS-24  Define the native PostgreSQL contract.
 *   Add the date, work item and reason for each future change.
 */
CREATE OR REPLACE PROCEDURE pas."UserRoles_u"(
    request_id          text,
    actor               text,
    uid                 text,
    expected            bigint,
    roles               text[],
    enabled             boolean
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
DECLARE
    prior pas."Profile";
BEGIN
    PERFORM pg_advisory_xact_lock(24);

    SELECT * INTO STRICT prior
      FROM pas."Profile"
     WHERE "UID" = uid
       FOR UPDATE;

    IF enabled IS NULL OR roles IS NULL OR
       cardinality(roles) <> (SELECT count(DISTINCT r) FROM unnest(roles) r) THEN
        RAISE EXCEPTION 'Invalid assignment' USING ERRCODE = '23514';
    END IF;

    IF cardinality(roles) <> (SELECT count(*) FROM pas."Role" WHERE "Name" = ANY(roles)) THEN
        RAISE EXCEPTION 'Unknown role' USING ERRCODE = '23503';
    END IF;

    CALL pas."Profile_u"(
        request_id, actor, 'update', uid, expected, prior."DisplayName",
        roles, '{}'::text[], prior."BrokerageID", enabled
    );
END
$$;
