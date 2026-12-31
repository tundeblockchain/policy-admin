/*
 * Description: Store an immutable formula version. No output.
 * Parameters: FormulaVersionId identifies the new snapshot for ProductVersionId.
 *             PolicyFeeGbp, MinimumAnnualGbp and Rounding are service-selected settings.
 *             Benefits supplies one row per benefit. ChangedBy is the verified actor.
 * Amendments:
 *   PAS-38  Initial typed simulation contract.
 */
CREATE PROCEDURE pas."FormulaVersion_u"(
    IN "FormulaVersionId" uuid,
    IN "ProductVersionId" uuid,
    IN "PolicyFeeGbp" numeric,
    IN "MinimumAnnualGbp" numeric,
    IN "Rounding" text,
    IN "Benefits" pas.formula_benefit[],
    IN "ChangedBy" text
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    record_key text := 'formula-version:' || "FormulaVersionId";
BEGIN
    IF coalesce(cardinality("Benefits"), 0) = 0 THEN
        RAISE EXCEPTION 'Missing benefit definitions' USING ERRCODE = '23514';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key, "ChangedBy", 'formula.version.create')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."FormulaVersion" (
        "FormulaVersionId", "ProductVersionId", "PolicyFeeGbp", "MinimumAnnualGbp", "Rounding",
        "EventID", "ChangedBy", "DateModified"
    ) VALUES (
        "FormulaVersionId", "ProductVersionId", "PolicyFeeGbp", "MinimumAnnualGbp", "Rounding",
        event_id, "ChangedBy", transaction_timestamp()
    );

    INSERT INTO pas."FormulaBenefit" (
        "FormulaVersionId", "BenefitCode", "RateMultiplier", "MedicalLoadingPercent",
        "OccupationalLoadingPercent", "AnnualFeeGbp", "MinimumAnnualGbp", "ChangedBy", "DateModified"
    )
    SELECT "FormulaVersionId", b.*, "ChangedBy", transaction_timestamp()
      FROM unnest("Benefits") b;

    CALL pas."Audit_i"(event_id, record_key, 'ProductVersionId', NULL, "ProductVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'PolicyFeeGbp', NULL, "PolicyFeeGbp"::text);
    CALL pas."Audit_i"(event_id, record_key, 'MinimumAnnualGbp', NULL, "MinimumAnnualGbp"::text);
    CALL pas."Audit_i"(event_id, record_key, 'Rounding', NULL, "Rounding");
    CALL pas."Audit_i"(event_id, record_key, 'BenefitCount', NULL, cardinality("Benefits")::text);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."FormulaVersion_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."FormulaVersion_u" TO pas_api;
