/*
 * Description: Retrieve restricted underwriting history for an authorised quote.
 * Parameters: QuoteId identifies the quote. Actions returns typed rows across all submissions
 *             newest first, with ordered loadings and terms. Missing collections are empty arrays.
 *             Content is always NULL. FileName and MediaType identify attachments.
 * Amendments:
 *   2027-01-02 PAS-34 / PAS-36 Initial action history.
 *   2027-01-02 PAS-34 / PAS-36 Return reassignment, terms and metadata independently of bytes.
 */
CREATE PROCEDURE pas."UnderwritingAction_f"(
    IN "QuoteId" uuid,
    OUT "Actions" pas.underwriting_action[]
)
LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog
AS $$
    SELECT ARRAY(
        SELECT ROW(
            a."Revision", a."SubmissionId", a."Kind", a."Life", a."RelatedRevision",
            a."Category", a."DueDate", a."Outcome", a."Reason", a."AnnualGbp",
            a."ExpiresAt", a."ChangedBy", a."DateModified",
            ARRAY(
                SELECT ROW(l."Life", l."Benefit", l."Kind", l."Amount")::pas.underwriting_loading
                  FROM pas."UnderwritingLoading" l
                 WHERE (l."QuoteId", l."Revision") = (a."QuoteId", a."Revision")
                 ORDER BY l."Position"
            ),
            a."ActorUid", a."AssigneeUid",
            ARRAY(
                SELECT ROW(t."Life", t."Benefit", t."Kind", t."Reason")::pas.underwriting_term
                  FROM pas."UnderwritingTerm" t
                 WHERE (t."QuoteId", t."Revision") = (a."QuoteId", a."Revision")
                 ORDER BY t."Position"
            ),
            e."FileName", e."MediaType", NULL::bytea
        )::pas.underwriting_action
          FROM pas."UnderwritingAction" a
          LEFT JOIN pas."EvidenceContent" e USING ("QuoteId", "Revision")
         WHERE a."QuoteId" = $1
         ORDER BY a."Revision" DESC
    );
$$;

REVOKE EXECUTE ON PROCEDURE pas."UnderwritingAction_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."UnderwritingAction_f" TO pas_api;
