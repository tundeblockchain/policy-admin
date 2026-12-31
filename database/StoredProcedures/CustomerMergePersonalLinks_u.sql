/*
 * Description: Move the duplicate's personal links to the survivor under the approved
 *              merge event. Archive original endpoints and call the previous link writer
 *              with the same event e, actor, reference pair and selected fields.
 * Amendments:
 *   PAS-31  Keep relationship references intact when a duplicate is archived.
 */
ALTER PROCEDURE pas."CustomerMergeLinks_u" RENAME TO "CustomerMergeExistingLinks_u";

CREATE PROCEDURE pas."CustomerMergeLinks_u"(
    IN e bigint,
    IN actor text,
    IN keep_ref text,
    IN old_ref text,
    IN fields text[]
)
LANGUAGE plpgsql SET search_path = pg_catalog
AS $$
DECLARE
    prior pas."PersonalRelationship";
    key text;
BEGIN
    FOR prior IN
        SELECT * FROM pas."PersonalRelationship"
         WHERE "Reference" = old_ref OR "RelatedReference" = old_ref
         FOR UPDATE
    LOOP
        key := 'personal-relationship:' || prior."Id";
        INSERT INTO pas."PersonalRelationship_A" SELECT prior.*, e;
        UPDATE pas."PersonalRelationship"
           SET "Reference" = CASE WHEN "Reference" = old_ref THEN keep_ref ELSE "Reference" END,
               "RelatedReference" = CASE WHEN "RelatedReference" = old_ref THEN keep_ref ELSE "RelatedReference" END,
               "EventID" = e, "ChangedBy" = actor, "DateModified" = transaction_timestamp()
         WHERE "Id" = prior."Id";
        CALL pas."Audit_i"(e, key,
            CASE WHEN prior."Reference" = old_ref THEN 'Reference' ELSE 'RelatedReference' END, old_ref, keep_ref);
    END LOOP;
    CALL pas."CustomerMergeExistingLinks_u"(e, actor, keep_ref, old_ref, fields);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerMergeLinks_u" FROM PUBLIC;
