/*
 * Description: Insert initial address or archive and close the selected period before inserting its successor.
 * Amendments:
 *   PAS-28  Initial typed customer contract.
 */
CREATE PROCEDURE pas."CustomerAddress_u"(
    request_id text,
    actor text,
    customer_reference text,
    address_use text,
    address_source text,
    line1 text,
    line2 text,
    town text,
    county text,
    postcode text,
    country text,
    effective_from date,
    effective_until date,
    previous_start date
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
DECLARE
    e bigint;
    prior pas."CustomerAddress";
BEGIN
    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor, 'customer.address')
    RETURNING "EventID" INTO e;

    IF previous_start IS NOT NULL THEN
        SELECT * INTO STRICT prior
          FROM pas."CustomerAddress"
         WHERE "CustomerReference" = customer_reference
           AND "Use" = address_use AND "EffectiveFrom" = previous_start
           AND "EffectiveUntilExclusive" IS NOT DISTINCT FROM effective_until
           FOR UPDATE;

        INSERT INTO pas."CustomerAddress_A" SELECT prior.*, e;

        UPDATE pas."CustomerAddress"
           SET "EffectiveUntilExclusive" = effective_from, "EventID" = e,
               "ChangedBy" = actor, "DateModified" = transaction_timestamp()
         WHERE "CustomerReference" = customer_reference
           AND "Use" = address_use AND "EffectiveFrom" = previous_start;
    END IF;

    INSERT INTO pas."CustomerAddress" (
        "CustomerReference", "Use", "Source", "Line1", "Line2", "Town", "County",
        "Postcode", "Country", "EffectiveFrom", "EffectiveUntilExclusive",
        "EventID", "ChangedBy", "DateModified"
    )
    VALUES (
        customer_reference, address_use, address_source, line1, line2, town, county,
        postcode, country, effective_from, effective_until, e, actor, transaction_timestamp()
    );

    CALL pas."Audit_i"(e, customer_reference, 'Line1', prior."Line1", line1);
    CALL pas."Audit_i"(e, customer_reference, 'Line2', prior."Line2", line2);
    CALL pas."Audit_i"(e, customer_reference, 'Town', prior."Town", town);
    CALL pas."Audit_i"(e, customer_reference, 'County', prior."County", county);
    CALL pas."Audit_i"(e, customer_reference, 'Postcode', prior."Postcode", postcode);
    CALL pas."Audit_i"(e, customer_reference, 'Country', prior."Country", country);
    CALL pas."Audit_i"(e, customer_reference, 'Source', prior."Source", address_source);
    CALL pas."Audit_i"(e, customer_reference, 'EffectiveFrom', prior."EffectiveFrom"::text, effective_from::text);
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerAddress_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CustomerAddress_u" TO pas_api;
