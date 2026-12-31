/*
 * Description: Append one Version and audit its supplied configuration. ChangedBy is the
 *              verified actor. Replace the input timestamp with transaction time.
 *              A repeated version key fails atomically. No output.
 * Amendments:
 *   PAS-33  Initial typed contract.
 */
CREATE PROCEDURE pas."ProductVersion_u"(
    IN "Version" pas.product_version_result
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    record_key text := 'product-version:' || "Version"."ProductVersionId";
BEGIN
    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key, "Version"."ChangedBy", 'product.version.create')
    RETURNING "EventID" INTO event_id;

    "Version"."DateModified" := transaction_timestamp();
    INSERT INTO pas."ProductVersion" (
        "ProductVersionId",
        "EffectiveFrom",
        "EffectiveTo",
        "Status",
        "MinimumEntryAge",
        "MaximumEntryAge",
        "MaximumExpiryAge",
        "MinimumTermYears",
        "MaximumTermYears",
        "MinimumCoverGbp",
        "MaximumCoverGbp",
        "AllowSingle",
        "AllowJointFirstDeath",
        "AllowAccelerated",
        "AllowAdditional",
        "MinimumCriticalIllnessGbp",
        "MaximumCriticalIllnessGbp",
        "RatePrecision",
        "AllowZeroRates",
        "CoverBands",
        "ChangedBy",
        "DateModified",
        "EventID"
    )
    SELECT "Version".*, event_id;

    CALL pas."Audit_i"(event_id, record_key, 'EffectiveFrom', NULL, "Version"."EffectiveFrom"::text);
    CALL pas."Audit_i"(event_id, record_key, 'EffectiveTo', NULL, "Version"."EffectiveTo"::text);
    CALL pas."Audit_i"(event_id, record_key, 'Status', NULL, "Version"."Status"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MinimumEntryAge', NULL, "Version"."MinimumEntryAge"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MaximumEntryAge', NULL, "Version"."MaximumEntryAge"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MaximumExpiryAge', NULL, "Version"."MaximumExpiryAge"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MinimumTermYears', NULL, "Version"."MinimumTermYears"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MaximumTermYears', NULL, "Version"."MaximumTermYears"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MinimumCoverGbp', NULL, "Version"."MinimumCoverGbp"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MaximumCoverGbp', NULL, "Version"."MaximumCoverGbp"::text);
    CALL pas."Audit_i"(event_id, record_key, 'AllowSingle', NULL, "Version"."AllowSingle"::text);
    CALL pas."Audit_i"(event_id, record_key, 'AllowJointFirstDeath', NULL, "Version"."AllowJointFirstDeath"::text);
    CALL pas."Audit_i"(event_id, record_key, 'AllowAccelerated', NULL, "Version"."AllowAccelerated"::text);
    CALL pas."Audit_i"(event_id, record_key, 'AllowAdditional', NULL, "Version"."AllowAdditional"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MinimumCriticalIllnessGbp', NULL, "Version"."MinimumCriticalIllnessGbp"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MaximumCriticalIllnessGbp', NULL, "Version"."MaximumCriticalIllnessGbp"::text);
    CALL pas."Audit_i"(event_id, record_key, 'RatePrecision', NULL, "Version"."RatePrecision"::text);
    CALL pas."Audit_i"(event_id, record_key, 'AllowZeroRates', NULL, "Version"."AllowZeroRates"::text);
    CALL pas."Audit_i"(event_id, record_key, 'CoverBands', NULL, "Version"."CoverBands"::text);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."ProductVersion_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."ProductVersion_u" TO pas_api;
