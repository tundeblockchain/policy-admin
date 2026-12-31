/*
 * Description: Append one RateVersionId under ProductVersionId for [EffectiveFrom, EffectiveTo).
 *              Each array position pairs one canonical life key and term, benefit, band and rate.
 *              Single life uses null second-life elements. ChangedBy and Status come from the service.
 *              No output. An invalid row rolls back the import and its audit.
 * Amendments:
 *   PAS-37  Initial typed contract.
 */
CREATE PROCEDURE pas."RateVersion_u"(
    IN "ProductVersionId" uuid,
    IN "RateVersionId" uuid,
    IN "EffectiveFrom" date,
    IN "EffectiveTo" date,
    IN "FirstAges" integer[],
    IN "FirstSmokers" boolean[],
    IN "SecondAges" integer[],
    IN "SecondSmokers" boolean[],
    IN "Terms" integer[],
    IN "BenefitCodes" text[],
    IN "CoverBands" text[],
    IN "AnnualRates" numeric[],
    IN "ChangedBy" text,
    IN "Status" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    record_key text := 'rate-version:' || "RateVersionId";
    row_count integer := cardinality("AnnualRates");
BEGIN
    IF row_count IS NULL OR row_count <= 0 OR EXISTS (
        SELECT FROM unnest(ARRAY[
            cardinality("FirstAges"), cardinality("FirstSmokers"),
            cardinality("SecondAges"), cardinality("SecondSmokers"),
            cardinality("Terms"), cardinality("BenefitCodes"), cardinality("CoverBands")
        ]) AS sizes(n)
        WHERE sizes.n IS DISTINCT FROM row_count
    ) THEN
        RAISE EXCEPTION 'Inconsistent rate column sizes' USING ERRCODE = '2202E';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key, "ChangedBy", 'rate.version.create')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."RateVersion" (
        "RateVersionId", "ProductVersionId", "EffectiveFrom", "EffectiveTo", "Status",
        "RowCount", "EventID", "ChangedBy", "DateModified"
    )
    VALUES (
        "RateVersionId", "ProductVersionId", "EffectiveFrom", "EffectiveTo", "Status",
        row_count, event_id, "ChangedBy", transaction_timestamp()
    );

    INSERT INTO pas."Rate" (
        "RateVersionId", "FirstAge", "FirstSmoker", "SecondAge", "SecondSmoker",
        "TermYears", "BenefitCode", "CoverBand", "AnnualRate", "ChangedBy", "DateModified"
    )
    SELECT "RateVersionId", rates.*, "ChangedBy", transaction_timestamp()
      FROM unnest(
          "FirstAges", "FirstSmokers", "SecondAges", "SecondSmokers",
          "Terms", "BenefitCodes", "CoverBands", "AnnualRates"
      ) AS rates;

    CALL pas."Audit_i"(event_id, record_key, 'ProductVersionId', NULL, "ProductVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'EffectiveFrom', NULL, "EffectiveFrom"::text);
    CALL pas."Audit_i"(event_id, record_key, 'EffectiveTo', NULL, "EffectiveTo"::text);
    CALL pas."Audit_i"(event_id, record_key, 'Status', NULL, "Status");
    CALL pas."Audit_i"(event_id, record_key, 'RowCount', NULL, row_count::text);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."RateVersion_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."RateVersion_u" TO pas_api;
