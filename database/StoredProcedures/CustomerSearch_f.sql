/*
 * Description: Find summaries using literal text and the caller-supplied assignment filter.
 * Amendments:
 *   PAS-28  Initial typed customer contract.
 */
CREATE PROCEDURE pas."CustomerSearch_f"(
    search_text text,
    brokerage_id text,
    assigned_subject text,
    OUT customers refcursor
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
BEGIN
    customers := 'customer_results';
    OPEN customers FOR
        SELECT "Reference", "GivenNames", "Surname"
          FROM pas."Customer"
         WHERE (brokerage_id IS NULL OR "BrokerageId" = brokerage_id)
           AND (assigned_subject IS NULL OR "AssignedSubject" = assigned_subject)
           AND strpos(lower("Reference" || ' ' || "GivenNames" || ' ' || "Surname"), lower(search_text)) > 0
         ORDER BY "Surname", "GivenNames", "Reference";
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerSearch_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerSearch_f" TO pas_api;
