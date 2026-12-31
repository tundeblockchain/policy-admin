/*
 * Description: Read synthetic results newest first, with exact version IDs and answers.
 * Parameters: RuleVersionId selects a single immutable rule set. Simulations contains
 *             matches in supplied order and answers by field and occurrence, or an empty array.
 * Amendments:
 *   PAS-35  Preserve independently simulated outcomes.
 */
CREATE PROCEDURE pas."RuleSimulation_f"(
    IN "RuleVersionId" uuid,
    OUT "Simulations" pas.rule_simulation_result[]
)
LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog
AS $$
    SELECT ARRAY(
        SELECT ROW(
            s."SimulationId", q."ProductVersionId", q."QuestionnaireVersionId", s."RuleVersionId",
            s."Scenario", s."Outcome",
            ARRAY(
                SELECT m."RuleCode" FROM pas."SimulationMatch" m
                 WHERE m."SimulationId" = s."SimulationId"
                 ORDER BY m."Position"
            ),
            ARRAY(
                SELECT ROW(a."FieldCode", a."Occurrence", a."Values")::pas.simulation_answer
                  FROM pas."SimulationAnswer" a
                 WHERE a."SimulationId" = s."SimulationId"
                 ORDER BY a."FieldCode", a."Occurrence"
            ),
            s."ChangedBy", s."DateModified"
        )::pas.rule_simulation_result
          FROM pas."RuleSimulation" s
          JOIN pas."QuestionnaireVersion" q USING ("QuestionnaireVersionId")
         WHERE s."RuleVersionId" = $1
         ORDER BY s."EventID" DESC
    );
$$;

REVOKE EXECUTE ON PROCEDURE pas."RuleSimulation_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."RuleSimulation_f" TO pas_api;
