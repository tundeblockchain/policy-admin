/*
 * Description: Append an immutable QuestionnaireVersion with its ordered fields. No output.
 * Parameters: ProductVersionId identifies the parent. QuestionnaireVersionId is a fresh key.
 *             Fields contains typed definitions. ChangedBy is the verified username.
 * Amendments:
 *   PAS-35  Persist independently versioned definitions.
 */
CREATE PROCEDURE pas."QuestionnaireVersion_u"(
    IN "ProductVersionId" uuid,
    IN "QuestionnaireVersionId" uuid,
    IN "Fields" pas.questionnaire_field[],
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    record_key text := 'questionnaire-version:' || "QuestionnaireVersionId";
BEGIN
    IF "Fields" IS NULL THEN
        RAISE EXCEPTION 'Missing fields array' USING ERRCODE = '22004';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key, "ChangedBy", 'questionnaire.version.create')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."QuestionnaireVersion" (
        "QuestionnaireVersionId", "ProductVersionId", "EventID", "ChangedBy", "DateModified"
    )
    VALUES ("QuestionnaireVersionId", "ProductVersionId", event_id, "ChangedBy", transaction_timestamp());

    INSERT INTO pas."QuestionnaireField" (
        "QuestionnaireVersionId", "Code", "Position", "Label", "Kind", "Required", "Options",
        "ParentCode", "VisibleWhenCode", "VisibleWhenValue", "ChangedBy", "DateModified"
    )
    SELECT "QuestionnaireVersionId", item.*, "ChangedBy", transaction_timestamp()
      FROM unnest("Fields") AS item;

    CALL pas."Audit_i"(event_id, record_key, 'ProductVersionId', NULL, "ProductVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'FieldCount', NULL, cardinality("Fields")::text);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."QuestionnaireVersion_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."QuestionnaireVersion_u" TO pas_api;
