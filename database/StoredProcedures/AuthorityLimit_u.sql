/*
 * Description: Store GBP limits for target_uid. expected_revision is zero for the first override.
 *              The service supplies the initial configured values for the first audit entry.
 * Amendments:
 *   Initial authority administration release.
 */
CREATE PROCEDURE pas."AuthorityLimit_u"(
    IN request_id text,
    IN actor_name text,
    IN target_uid text,
    IN expected_revision bigint,
    IN initial_underwriting numeric,
    IN initial_claims numeric,
    IN underwriting_limit numeric,
    IN claims_limit numeric
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    previous pas."AuthorityLimit";
    event_id bigint;
    record_key text := 'authority:' || target_uid;
BEGIN
    SELECT * INTO previous FROM pas."AuthorityLimit" WHERE "Uid" = target_uid FOR UPDATE;
    IF coalesce(previous."EventID", 0) IS DISTINCT FROM expected_revision THEN
        RAISE EXCEPTION 'Stale authority revision' USING ERRCODE = 'P0002';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor_name, 'authority.update') RETURNING "EventID" INTO event_id;

    IF previous."EventID" IS NULL THEN
        INSERT INTO pas."AuthorityLimit" ("Uid", "Underwriting", "Claims", "EventID", "ChangedBy", "DateModified")
        VALUES (target_uid, underwriting_limit, claims_limit, event_id, actor_name, transaction_timestamp());
    ELSE
        INSERT INTO pas."AuthorityLimit_A" SELECT previous.*, event_id;
        UPDATE pas."AuthorityLimit"
           SET "Underwriting" = underwriting_limit, "Claims" = claims_limit,
               "EventID" = event_id, "ChangedBy" = actor_name, "DateModified" = transaction_timestamp()
         WHERE "Uid" = target_uid;
    END IF;

    CALL pas."Audit_i"(event_id, record_key, 'Underwriting',
        trim_scale(coalesce(previous."Underwriting", initial_underwriting))::text, trim_scale(underwriting_limit)::text);
    CALL pas."Audit_i"(event_id, record_key, 'Claims',
        trim_scale(coalesce(previous."Claims", initial_claims))::text, trim_scale(claims_limit)::text);
END
$$;
REVOKE EXECUTE ON PROCEDURE pas."AuthorityLimit_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."AuthorityLimit_u" TO pas_api;
