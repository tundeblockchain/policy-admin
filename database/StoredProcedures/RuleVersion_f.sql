/*
 * Description: Fetch versions newest first, including definitions in configured order.
 * Parameters: QuestionnaireVersionId scopes the request. Versions is empty when no records match.
 * Amendments:
 *   PAS-35  Return typed rules without flattening the version history.
 */
CREATE PROCEDURE pas."RuleVersion_f"(
    IN "QuestionnaireVersionId" uuid,
    OUT "Versions" pas.rule_version_result[]
)
LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog
AS $$
    SELECT ARRAY(
        SELECT ROW(
            v."QuestionnaireVersionId", v."RuleVersionId",
            ARRAY(
                SELECT ROW(
                    d."Code", d."Position", d."FieldCode", d."Operator", d."Operand",
                    d."Outcome", d."Reason"
                )::pas.underwriting_rule
                  FROM pas."UnderwritingRule" d
                 WHERE d."RuleVersionId" = v."RuleVersionId"
                 ORDER BY d."Position"
            ),
            v."ChangedBy", v."DateModified"
        )::pas.rule_version_result
          FROM pas."RuleVersion" v
         WHERE v."QuestionnaireVersionId" = $1
         ORDER BY v."EventID" DESC
    );
$$;

REVOKE EXECUTE ON PROCEDURE pas."RuleVersion_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."RuleVersion_f" TO pas_api;
