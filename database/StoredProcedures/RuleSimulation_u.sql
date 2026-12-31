/*
 * Description: Store one synthetic simulation and its exact answers and matches. No output.
 * Parameters: SimulationId is unique. ProductVersionId, QuestionnaireVersionId and RuleVersionId
 *             identify the source. Scenario is a synthetic name. Outcome and MatchedRuleCodes
 *             are supplied by the service. Answers identify field occurrences and their values.
 *             ChangedBy is the verified username.
 * Amendments:
 *   PAS-35  Keep version references and outcome together. Omit answers and scenario from audit.
 */
CREATE PROCEDURE pas."RuleSimulation_u"(
    IN "SimulationId" uuid,
    IN "ProductVersionId" uuid,
    IN "QuestionnaireVersionId" uuid,
    IN "RuleVersionId" uuid,
    IN "Scenario" text,
    IN "Outcome" text,
    IN "MatchedRuleCodes" text[],
    IN "Answers" pas.simulation_answer[],
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    record_key text := 'rule-simulation:' || "SimulationId";
    product_id ALIAS FOR "ProductVersionId";
    questionnaire_id ALIAS FOR "QuestionnaireVersionId";
BEGIN
    IF "MatchedRuleCodes" IS NULL OR "Answers" IS NULL THEN
        RAISE EXCEPTION 'Missing simulation arrays' USING ERRCODE = '22004';
    END IF;
    IF NOT EXISTS (
        SELECT FROM pas."QuestionnaireVersion" q
         WHERE q."ProductVersionId" = product_id AND q."QuestionnaireVersionId" = questionnaire_id
    ) THEN
        RAISE EXCEPTION 'Missing product questionnaire' USING ERRCODE = '23503';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key, "ChangedBy", 'rule.simulation.create')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."RuleSimulation" (
        "SimulationId", "RuleVersionId", "QuestionnaireVersionId", "Scenario", "Outcome",
        "EventID", "ChangedBy", "DateModified"
    )
    VALUES (
        "SimulationId", "RuleVersionId", questionnaire_id, "Scenario", "Outcome",
        event_id, "ChangedBy", transaction_timestamp()
    );

    INSERT INTO pas."SimulationAnswer" (
        "SimulationId", "QuestionnaireVersionId", "FieldCode", "Occurrence", "Values", "ChangedBy", "DateModified"
    )
    SELECT "SimulationId", questionnaire_id, a.*, "ChangedBy", transaction_timestamp()
      FROM unnest("Answers") AS a;

    INSERT INTO pas."SimulationMatch" (
        "SimulationId", "RuleVersionId", "RuleCode", "Position", "ChangedBy", "DateModified"
    )
    SELECT "SimulationId", "RuleVersionId", m.code, m.ordinality, "ChangedBy", transaction_timestamp()
      FROM unnest("MatchedRuleCodes") WITH ORDINALITY AS m(code, ordinality);

    CALL pas."Audit_i"(event_id, record_key, 'RuleVersionId', NULL, "RuleVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'Outcome', NULL, "Outcome");
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."RuleSimulation_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."RuleSimulation_u" TO pas_api;
