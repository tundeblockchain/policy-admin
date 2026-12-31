/*
 * Description: Read customers sharing a context with customer_reference.
 *              brokerage_id and assigned_subject filter both ends of the link.
 *              source_visible distinguishes unavailable customers from empty results.
 *              relationships returns one row per related customer and shared context.
 * Amendments:
 *   PAS-30  Resolve merged references before testing both sides of the relationship.
 *   PAS-31  Initial scoped read for Customer 360.
 */
CREATE OR REPLACE PROCEDURE pas."CustomerRelationship_f"(
    IN customer_reference text,
    IN brokerage_id text,
    IN assigned_subject text,
    OUT source_visible boolean,
    OUT relationships refcursor
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
BEGIN
    customer_reference := coalesce(
        (SELECT "Survivor" FROM pas."CustomerAlias" WHERE "Reference" = customer_reference),
        customer_reference);
    SELECT EXISTS (
        SELECT FROM pas."Customer"
         WHERE "Reference" = customer_reference
           AND (brokerage_id IS NULL OR "BrokerageId" = brokerage_id)
           AND (assigned_subject IS NULL OR "AssignedSubject" = assigned_subject)
    ) INTO source_visible;

    relationships := 'customer_relationships';
    OPEN relationships FOR
        WITH shared AS (
            SELECT DISTINCT "Context"
              FROM pas."CustomerRelationship"
             WHERE source_visible AND "Reference" = customer_reference
        )
        SELECT c."Reference",
               c."GivenNames" || ' ' || c."Surname" AS "DisplayName",
               array_agg(r."Role" ORDER BY r."Role") AS "Roles"
          FROM shared s
          JOIN pas."CustomerRelationship" r ON r."Context" = s."Context"
          JOIN pas."Customer" c ON c."Reference" = r."Reference"
         WHERE c."Reference" <> customer_reference
           AND (brokerage_id IS NULL OR c."BrokerageId" = brokerage_id)
           AND (assigned_subject IS NULL OR c."AssignedSubject" = assigned_subject)
         GROUP BY c."Reference", r."Context"
         ORDER BY c."Reference", r."Context";
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerRelationship_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerRelationship_f" TO pas_api;
