/*
 * Description: Fetch scoped candidates for an optional birth date and the postcode
 *              for address_use at effective_date. The service supplies the brokerage
 *              and assignment filters and compares names and postcodes.
 * Amendments:
 *   PAS-30  Initial candidate lookup.
 */
CREATE PROCEDURE pas."CustomerMatches_f"(
    brokerage_id text,
    assigned_subject text,
    birth_date date,
    effective_date date,
    address_use text,
    OUT candidates refcursor
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    candidates := 'customer_candidates';
    OPEN candidates FOR
        SELECT c."Reference", c."GivenNames", c."Surname", a."Postcode"
          FROM pas."Customer" c
          LEFT JOIN pas."CustomerAddress" a
            ON a."CustomerReference" = c."Reference" AND a."Use" = address_use
           AND a."EffectiveFrom" <= effective_date
           AND (a."EffectiveUntilExclusive" IS NULL OR effective_date < a."EffectiveUntilExclusive")
         WHERE (brokerage_id IS NULL OR c."BrokerageId" = brokerage_id)
           AND (assigned_subject IS NULL OR c."AssignedSubject" = assigned_subject)
           AND (birth_date IS NULL OR c."DateOfBirth" = birth_date)
         ORDER BY c."Surname", c."GivenNames", c."Reference";
END;
$$;
REVOKE EXECUTE ON PROCEDURE pas."CustomerMatches_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerMatches_f" TO pas_api;
