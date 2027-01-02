/*
 * Description: Load a single restricted evidence attachment after service authorisation.
 * Parameters: QuoteId and Revision identify the attachment action on its owning quote.
 *             Content returns the original bytes, or NULL if that pair has no attachment.
 * Amendments:
 *   2027-01-02 PAS-34 Initial read of evidence bytes independently of action history.
 */
CREATE PROCEDURE pas."EvidenceContent_f"(
    IN "QuoteId" uuid,
    IN "Revision" integer,
    OUT "Content" bytea
)
LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog
AS $$
    -- Keep the OUT row even when there is no matching attachment.
    SELECT (
        SELECT e."Content"
          FROM pas."EvidenceContent" e
         WHERE e."QuoteId" = $1 AND e."Revision" = $2
    );
$$;

REVOKE EXECUTE ON PROCEDURE pas."EvidenceContent_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."EvidenceContent_f" TO pas_api;
