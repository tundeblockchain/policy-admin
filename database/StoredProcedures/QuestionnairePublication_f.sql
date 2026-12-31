/*
 * Description: Load the review queue and immutable definitions in a single snapshot.
 * Parameters: No inputs. Rows returns attempts with the current event as Revision.
 *             Questionnaires and Rules include unsubmitted versions and their original authors.
 * Result: Three typed arrays, newest first. Empty sets produce empty arrays. No simulation answers.
 * Amendments:
 *   2026-12-31  PAS-35  Expose the definition pairs for submission and independent review.
 */
CREATE PROCEDURE pas."QuestionnairePublication_f"(
    OUT "Rows" pas.questionnaire_publication_result[],
    OUT "Questionnaires" pas.questionnaire_version_result[],
    OUT "Rules" pas.rule_version_result[]
)
LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog
AS $$
    SELECT ARRAY(
        SELECT ROW(
            a."Id", a."QuestionnaireVersionId", a."RuleVersionId", a."Status",
            a."MakerUid", a."Maker", a."Checker", a."EventID", a."Reason",
            a."ChangedBy", a."DateModified"
        )::pas.questionnaire_publication_result
          FROM pas."QuestionnairePublication" a
         ORDER BY a."EventID" DESC
    ), ARRAY(
        SELECT ROW(
            q."ProductVersionId", q."QuestionnaireVersionId",
            ARRAY(
                SELECT ROW(
                    f."Code", f."Position", f."Label", f."Kind", f."Required",
                    f."Options", f."ParentCode", f."VisibleWhenCode", f."VisibleWhenValue"
                )::pas.questionnaire_field
                  FROM pas."QuestionnaireField" f
                 WHERE f."QuestionnaireVersionId" = q."QuestionnaireVersionId"
                 ORDER BY f."Position"
            ),
            q."ChangedBy", q."DateModified"
        )::pas.questionnaire_version_result
          FROM pas."QuestionnaireVersion" q
         ORDER BY q."EventID" DESC
    ), ARRAY(
        SELECT ROW(
            v."QuestionnaireVersionId", v."RuleVersionId",
            ARRAY(
                SELECT ROW(
                    r."Code", r."Position", r."FieldCode", r."Operator", r."Operand",
                    r."Outcome", r."Reason"
                )::pas.underwriting_rule
                  FROM pas."UnderwritingRule" r
                 WHERE r."RuleVersionId" = v."RuleVersionId"
                 ORDER BY r."Position"
            ),
            v."ChangedBy", v."DateModified"
        )::pas.rule_version_result
          FROM pas."RuleVersion" v
         ORDER BY v."EventID" DESC
    );
$$;

REVOKE EXECUTE ON PROCEDURE pas."QuestionnairePublication_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."QuestionnairePublication_f" TO pas_api;
