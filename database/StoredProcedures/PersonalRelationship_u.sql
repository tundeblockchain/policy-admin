/*
 * Description: Store one link in its original orientation with supplied business dates.
 *              A null expected_revision inserts link_id. Amendments lock and archive
 *              the exact original pair and revision. actor is the verified username.
 * Amendments:
 *   PAS-31  Preserve one prior version and field changes per amendment.
 */
CREATE PROCEDURE pas."PersonalRelationship_u"(
    IN request_id text,
    IN actor text,
    IN link_id uuid,
    IN source_reference text,
    IN target_reference text,
    IN relationship_type text,
    IN starts date,
    IN ends_exclusive date,
    IN expected_revision bigint
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    e bigint;
    prior pas."PersonalRelationship";
    key text := 'personal-relationship:' || link_id;
BEGIN
    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor, 'customer.relationship.save') RETURNING "EventID" INTO e;

    IF expected_revision IS NULL THEN
        INSERT INTO pas."PersonalRelationship" (
            "Id", "Reference", "RelatedReference", "Type", "EffectiveFrom", "EffectiveUntilExclusive",
            "EventID", "ChangedBy", "DateModified"
        )
        VALUES (link_id, source_reference, target_reference, relationship_type, starts, ends_exclusive,
                e, actor, transaction_timestamp());
    ELSE
        SELECT * INTO STRICT prior FROM pas."PersonalRelationship"
         WHERE "Id" = link_id AND "Reference" = source_reference AND "RelatedReference" = target_reference
           AND "EventID" = expected_revision FOR UPDATE;

        INSERT INTO pas."PersonalRelationship_A" SELECT prior.*, e;
        UPDATE pas."PersonalRelationship"
           SET "Type" = relationship_type, "EffectiveFrom" = starts, "EffectiveUntilExclusive" = ends_exclusive,
               "EventID" = e, "ChangedBy" = actor, "DateModified" = transaction_timestamp()
         WHERE "Id" = link_id;
    END IF;

    CALL pas."Audit_i"(e, key, 'Reference', prior."Reference", source_reference);
    CALL pas."Audit_i"(e, key, 'RelatedReference', prior."RelatedReference", target_reference);
    CALL pas."Audit_i"(e, key, 'Type', prior."Type", relationship_type);
    CALL pas."Audit_i"(e, key, 'EffectiveFrom', prior."EffectiveFrom"::text, starts::text);
    CALL pas."Audit_i"(e, key, 'EffectiveUntilExclusive', prior."EffectiveUntilExclusive"::text, ends_exclusive::text);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."PersonalRelationship_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."PersonalRelationship_u" TO pas_api;
