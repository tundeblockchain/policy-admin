/*
 * Description: Fetch proposals and exact customer revisions in the same transaction.
 *              Pass refs for comparison, proposal_id for one proposal or both NULL for pending.
 *              The two cursors contain proposal metadata and customer revision/scope respectively.
 * Amendments:
 *   PAS-30  Initial typed comparison and decision reads.
 */
CREATE PROCEDURE pas."CustomerMerge_f"(
    IN refs text[],
    IN proposal_id bigint,
    OUT proposals refcursor,
    OUT customers refcursor
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    proposals := 'proposals';
    OPEN proposals FOR
        SELECT "Id", "Survivor", "Duplicate", "SurvivorRevision", "DuplicateRevision",
               "SelectedFields", "DuplicateFields", "Maker", "MakerName", "Revision", "Status"
          FROM pas."CustomerMerge"
         WHERE refs IS NULL
           AND ("Id" = proposal_id OR (proposal_id IS NULL AND "Status" = 'Pending'))
         ORDER BY "Id";

    customers := 'merge_customers';
    OPEN customers FOR
        WITH requested AS (
            SELECT unnest(refs) AS ref
            UNION
            SELECT unnest(ARRAY["Survivor", "Duplicate"])
              FROM pas."CustomerMerge"
             WHERE refs IS NULL
               AND ("Id" = proposal_id OR (proposal_id IS NULL AND "Status" = 'Pending'))
        )
        SELECT c."Reference",
               greatest(c."EventID",
                   (SELECT max("EventID") FROM pas."CustomerAddress" WHERE "CustomerReference" = c."Reference"),
                   (SELECT max("ReplacedBy") FROM pas."CustomerAddress_A" WHERE "CustomerReference" = c."Reference"),
                   (SELECT max("EventID") FROM pas."CustomerRelationship" WHERE "Reference" = c."Reference"),
                   (SELECT max("ReplacedBy") FROM pas."CustomerRelationship_A" WHERE "Reference" = c."Reference")
               ) AS "Revision",
               c."BrokerageId", c."AssignedSubject"
          FROM pas."Customer" c JOIN requested r ON c."Reference" = r.ref
         ORDER BY c."Reference";
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerMerge_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerMerge_f" TO pas_api;
