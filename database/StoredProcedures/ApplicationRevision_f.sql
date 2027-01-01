/*
 * Description: Read immutable disclosure revisions with each life's assessment and matched rules.
 * Parameters: QuoteId identifies the authorised application header. Revisions returns typed snapshots,
 *             newest first, with lives in position order and matches in their original service order.
 *             Missing collections return empty arrays. Only the service may release permitted fields.
 * Amendments:
 *   2027-01-01 PAS-29 / PAS-32 Initial retrieval of drafts, submissions and assessment evidence.
 */
CREATE PROCEDURE pas."ApplicationRevision_f"(
    IN "QuoteId" uuid,
    OUT "Revisions" pas.application_revision[]
)
LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog
AS $$
    SELECT ARRAY(
        SELECT ROW(
            r."Revision", r."SubmissionId",
            ARRAY(
                SELECT ROW(
                    l."Life",
                    ARRAY(
                        SELECT ROW(a."FieldCode", a."Occurrence", a."Values")::pas.simulation_answer
                          FROM pas."ApplicationAnswer" a
                         WHERE (a."QuoteId", a."Revision", a."Life") = (l."QuoteId", l."Revision", l."Life")
                         ORDER BY a."FieldCode", a."Occurrence"
                    ),
                    l."Declaration", l."Consent", l."RuleVersionId", l."Outcome", l."Disposition",
                    ARRAY(
                        SELECT ROW(m."Code", m."Outcome", m."Reason")::pas.application_match
                          FROM pas."ApplicationMatch" m
                         WHERE (m."QuoteId", m."Revision", m."Life") = (l."QuoteId", l."Revision", l."Life")
                         ORDER BY m."Position"
                    )
                )::pas.application_life
                  FROM pas."ApplicationLife" l
                 WHERE (l."QuoteId", l."Revision") = (r."QuoteId", r."Revision")
                 ORDER BY l."Life"
            ),
            r."ChangedBy", r."DateModified"
        )::pas.application_revision
          FROM pas."ApplicationRevision" r
         WHERE r."QuoteId" = $1
         ORDER BY r."Revision" DESC
    );
$$;

REVOKE EXECUTE ON PROCEDURE pas."ApplicationRevision_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ApplicationRevision_f" TO pas_api;
