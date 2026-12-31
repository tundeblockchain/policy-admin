/*
 * Description: Fetch versions newest first, including definitions in configured order.
 * Parameters: ProductVersionId scopes the request. Versions is empty when no records match.
 * Amendments:
 *   PAS-35  Return typed fields without flattening the version history.
 */
CREATE PROCEDURE pas."QuestionnaireVersion_f"(
    IN "ProductVersionId" uuid,
    OUT "Versions" pas.questionnaire_version_result[]
)
LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog
AS $$
    SELECT ARRAY(
        SELECT ROW(
            v."ProductVersionId", v."QuestionnaireVersionId",
            ARRAY(
                SELECT ROW(
                    d."Code", d."Position", d."Label", d."Kind", d."Required",
                    d."Options", d."ParentCode", d."VisibleWhenCode", d."VisibleWhenValue"
                )::pas.questionnaire_field
                  FROM pas."QuestionnaireField" d
                 WHERE d."QuestionnaireVersionId" = v."QuestionnaireVersionId"
                 ORDER BY d."Position"
            ),
            v."ChangedBy", v."DateModified"
        )::pas.questionnaire_version_result
          FROM pas."QuestionnaireVersion" v
         WHERE v."ProductVersionId" = $1
         ORDER BY v."EventID" DESC
    );
$$;

REVOKE EXECUTE ON PROCEDURE pas."QuestionnaireVersion_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."QuestionnaireVersion_f" TO pas_api;
