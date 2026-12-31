/*
 * Description: Archive displaced addresses and roles, move selected address timelines,
 *              relink roles and retain earlier references. e is the decision event,
 *              actor the username, keep_ref and old_ref the source references,
 *              fields the selected duplicate values.
 * Amendments:
 *   PAS-30  Retain original references and history under one decision event.
 */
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
    address pas."CustomerAddress";
    link pas."CustomerRelationship";
    alias_row pas."CustomerAlias";
    change record;
BEGIN
    FOR address IN
        DELETE FROM pas."CustomerAddress"
         WHERE "CustomerReference" = keep_ref AND ('addresses.' || "Use") = ANY(fields)
         RETURNING *
    LOOP
        INSERT INTO pas."CustomerAddress_A" SELECT address.*, e;
        CALL pas."Audit_i"(e, keep_ref, 'Address.' || address."Use" || '.' || address."EffectiveFrom",
            address."EventID"::text, NULL);
    END LOOP;

    FOR address IN
        DELETE FROM pas."CustomerAddress" WHERE "CustomerReference" = old_ref RETURNING *
    LOOP
        INSERT INTO pas."CustomerAddress_A" SELECT address.*, e;
        CALL pas."Audit_i"(e, old_ref, 'Address.' || address."Use" || '.' || address."EffectiveFrom",
            address."EventID"::text, NULL);
        IF ('addresses.' || address."Use") = ANY(fields) THEN
            address."CustomerReference" := keep_ref;
            address."EventID" := e;
            address."ChangedBy" := actor;
            address."DateModified" := transaction_timestamp();
            INSERT INTO pas."CustomerAddress" SELECT address.*;
            CALL pas."Audit_i"(e, keep_ref, 'AddressFrom.' || address."Use" || '.' || address."EffectiveFrom",
                NULL, old_ref);
        END IF;
    END LOOP;

    -- Compare each replaced address period by its original business key.
    FOR change IN
        WITH previous AS (
            SELECT * FROM pas."CustomerAddress_A" WHERE "ReplacedBy" = e
        ), current_rows AS (
            SELECT * FROM pas."CustomerAddress" WHERE "EventID" = e
        )
        SELECT "CustomerReference" AS ref, 'Address.' || "Use" || '.' || "EffectiveFrom" || '.' || item.label AS field,
               item.old_value, item.new_value
          FROM previous a FULL JOIN current_rows b USING ("CustomerReference", "Use", "EffectiveFrom")
          CROSS JOIN LATERAL (VALUES
              ('Line1', a."Line1"::text, b."Line1"::text),
              ('Line2', a."Line2"::text, b."Line2"::text),
              ('Town', a."Town"::text, b."Town"::text),
              ('County', a."County"::text, b."County"::text),
              ('Postcode', a."Postcode"::text, b."Postcode"::text),
              ('Country', a."Country"::text, b."Country"::text),
              ('Source', a."Source"::text, b."Source"::text),
              ('EffectiveUntilExclusive', a."EffectiveUntilExclusive"::text, b."EffectiveUntilExclusive"::text)
          ) AS item(label, old_value, new_value)
         WHERE item.old_value IS DISTINCT FROM item.new_value
    LOOP
        CALL pas."Audit_i"(e, change.ref, change.field, change.old_value, change.new_value);
    END LOOP;

    FOR link IN
        DELETE FROM pas."CustomerRelationship" WHERE "Reference" = old_ref RETURNING *
    LOOP
        INSERT INTO pas."CustomerRelationship_A" SELECT link.*, e;
        INSERT INTO pas."CustomerRelationship" ("Context", "Reference", "Role", "EventID", "ChangedBy", "DateModified")
        VALUES (link."Context", keep_ref, link."Role", e, actor, transaction_timestamp())
        ON CONFLICT ("Context", "Reference", "Role") DO NOTHING;
        CALL pas."Audit_i"(e, old_ref, 'Role.' || ARRAY[link."Context", link."Role"]::text, old_ref, keep_ref);
    END LOOP;

    FOR alias_row IN
        SELECT * FROM pas."CustomerAlias" WHERE "Survivor" = old_ref FOR UPDATE
    LOOP
        INSERT INTO pas."CustomerAlias_A" SELECT alias_row.*, e;
        UPDATE pas."CustomerAlias"
           SET "Survivor" = keep_ref, "EventID" = e, "ChangedBy" = actor, "DateModified" = transaction_timestamp()
         WHERE "Reference" = alias_row."Reference";
        CALL pas."Audit_i"(e, alias_row."Reference", 'Survivor', old_ref, keep_ref);
    END LOOP;
    INSERT INTO pas."CustomerAlias" ("Reference", "Survivor", "EventID", "ChangedBy", "DateModified")
    VALUES (old_ref, keep_ref, e, actor, transaction_timestamp());
    CALL pas."Audit_i"(e, old_ref, 'Survivor', NULL, keep_ref);
    CALL pas."Audit_i"(e, old_ref, 'Reference', old_ref, NULL);
    DELETE FROM pas."Customer" WHERE "Reference" = old_ref;
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerMergeLinks_u" FROM PUBLIC;
