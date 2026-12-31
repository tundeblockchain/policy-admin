/*
 * Description: Append an immutable RuleVersion with its ordered rules. No output.
 * Parameters: QuestionnaireVersionId identifies the parent. RuleVersionId is a fresh key.
 *             Rules contains typed definitions. ChangedBy is the verified username.
 * Amendments:
 *   PAS-35  Persist independently versioned definitions.
 */
CREATE PROCEDURE pas."RuleVersion_u"(
    IN "QuestionnaireVersionId" uuid,
    IN "RuleVersionId" uuid,
    IN "Rules" pas.underwriting_rule[],
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    record_key text := 'rule-version:' || "RuleVersionId";
BEGIN
    IF "Rules" IS NULL THEN
        RAISE EXCEPTION 'Missing rules array' USING ERRCODE = '22004';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key, "ChangedBy", 'rule.version.create')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."RuleVersion" (
        "RuleVersionId", "QuestionnaireVersionId", "EventID", "ChangedBy", "DateModified"
    )
    VALUES ("RuleVersionId", "QuestionnaireVersionId", event_id, "ChangedBy", transaction_timestamp());

    INSERT INTO pas."UnderwritingRule" (
        "RuleVersionId", "QuestionnaireVersionId", "Code", "Position", "FieldCode", "Operator", "Operand",
        "Outcome", "Reason", "ChangedBy", "DateModified"
    )
    SELECT "RuleVersionId", "QuestionnaireVersionId", item.*, "ChangedBy", transaction_timestamp()
      FROM unnest("Rules") AS item;

    CALL pas."Audit_i"(event_id, record_key, 'QuestionnaireVersionId', NULL, "QuestionnaireVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'RuleCount', NULL, cardinality("Rules")::text);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."RuleVersion_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."RuleVersion_u" TO pas_api;
