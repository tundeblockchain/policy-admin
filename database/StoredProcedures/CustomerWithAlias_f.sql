/*
 * Description: Fetch a single scoped customer with effective-dated address history.
 *              customer_reference may identify a current customer or archived duplicate.
 *              brokerage_id and assigned_subject limit the surviving customer.
 * Amendments:
 *   PAS-30  Redirect merged references with original access filters.
 *   PAS-28  Initial typed customer contract.
 */
CREATE OR REPLACE PROCEDURE pas."Customer_f"(
    customer_reference text,
    brokerage_id text,
    assigned_subject text,
    OUT customer refcursor,
    OUT addresses refcursor
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
DECLARE
    matched text;
BEGIN
    SELECT "Reference" INTO matched
      FROM pas."Customer"
     WHERE "Reference" = coalesce(
           (SELECT "Survivor" FROM pas."CustomerAlias" WHERE "Reference" = customer_reference),
           customer_reference)
       AND (brokerage_id IS NULL OR "BrokerageId" = brokerage_id)
       AND (assigned_subject IS NULL OR "AssignedSubject" = assigned_subject);

    customer := 'customer_record';
    OPEN customer FOR
        SELECT "Reference", "Title", "GivenNames", "Surname", "DateOfBirth"::timestamp AS "BirthDate",
               "Nationality", "CountryOfBirth", "CountryOfResidence", "Occupation", "Status", "Employer",
               "Email", "Mobile", "Telephone", "PreferredMethod", "MarketingEmail", "MarketingSms",
               "MarketingPhone", "MarketingPost", "IdentityStatus", "ScreeningStatus"
          FROM pas."Customer"
         WHERE "Reference" = matched;

    addresses := 'customer_addresses';
    OPEN addresses FOR
        SELECT "CustomerReference", "Use", "Source", "Line1", "Line2", "Town", "County", "Postcode", "Country",
               "EffectiveFrom"::timestamp AS "Starts", "EffectiveUntilExclusive"::timestamp AS "Ends"
          FROM pas."CustomerAddress"
         WHERE "CustomerReference" = matched
         ORDER BY "EffectiveFrom" DESC;
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."Customer_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Customer_f" TO pas_api;
