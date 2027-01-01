/*
 * Description: Attach ordered UpperLimits to a new product using its original event and actor.
 * Amendments:
 *   2026-12-31 PAS-22 Initial quotation contract.
 */
CREATE PROCEDURE pas."CoverBand_u"(
    IN "ProductVersionId" uuid,
    IN "UpperLimits" numeric[],
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    product_id ALIAS FOR "ProductVersionId";
    actor ALIAS FOR "ChangedBy";
    event_id bigint;
BEGIN
    SELECT p."EventID" INTO STRICT event_id FROM pas."ProductVersion" p
     WHERE p."ProductVersionId" = product_id AND p."ChangedBy" = actor
       AND p.xmin = pg_current_xact_id()::xid;

    INSERT INTO pas."CoverBand" ("ProductVersionId", "UpperLimits", "ChangedBy", "DateModified")
    VALUES (product_id, "UpperLimits", actor, transaction_timestamp());
    CALL pas."Audit_i"(event_id, 'cover-band:' || product_id, 'UpperLimits', NULL, "UpperLimits"::text);
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."CoverBand_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."CoverBand_u" TO pas_api;
