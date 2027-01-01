/*
 * Description: Fetch the original application header by the authorised quotation revision.
 * Parameters: QuoteId identifies the source. ApplicationReference and QuestionnaireVersionId identify the
 *             handoff and pinned form. ExpiresAt, ChangedBy and DateModified describe the original draft.
 * Result: All output fields are null when the draft has not been opened.
 * Amendments:
 *   2027-01-01 PAS-29 Initial draft retrieval.
 */
CREATE PROCEDURE pas."ApplicationDraft_f"(
    IN "QuoteId" uuid,
    OUT "ApplicationReference" text,
    OUT "QuestionnaireVersionId" uuid,
    OUT "ExpiresAt" timestamptz,
    OUT "ChangedBy" text,
    OUT "DateModified" timestamptz
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    source_id ALIAS FOR "QuoteId";
BEGIN
    SELECT d."ApplicationReference", d."QuestionnaireVersionId", d."ExpiresAt", d."ChangedBy", d."DateModified"
      INTO "ApplicationReference", "QuestionnaireVersionId", "ExpiresAt", "ChangedBy", "DateModified"
      FROM pas."ApplicationDraft" d
     WHERE d."QuoteId" = source_id;
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."ApplicationDraft_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ApplicationDraft_f" TO pas_api;
