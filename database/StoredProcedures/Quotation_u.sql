/*
 * Description: Save the priced Quote, matching Covers and Benefits, and their audit event atomically.
 * Amendments:
 *   2026-12-31 PAS-22 Initial quotation contract.
 */
CREATE PROCEDURE pas."Quotation_u"(
    IN "Quote" pas.quote_input,
    IN "Covers" pas.simulation_cover[],
    IN "Benefits" pas.simulation_benefit[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    event_id bigint;
    record_key text := 'quotation:' || "Quote"."QuoteId";
    actor text := "Quote"."ChangedBy";
    inserted integer;
BEGIN
    IF NOT EXISTS (
        SELECT FROM pas."RateVersion" r JOIN pas."FormulaVersion" f USING ("ProductVersionId")
         WHERE r."RateVersionId" = "Quote"."RateVersionId"
           AND f."FormulaVersionId" = "Quote"."FormulaVersionId"
           AND r."ProductVersionId" = "Quote"."ProductVersionId"
    ) THEN
        RAISE EXCEPTION 'Inconsistent quotation versions' USING ERRCODE = '23503';
    END IF;

    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (record_key, actor, 'quotation.create')
    RETURNING "EventID" INTO event_id;

    INSERT INTO pas."Quotation" (
        "QuoteId", "Reference", "ProductVersionId", "RateVersionId", "FormulaVersionId",
        "BrokerageId", "AssignedSubject", "FirstCustomerReference", "SecondCustomerReference",
        "ProposedStartDate", "FirstBirthDate", "FirstSmoker", "SecondBirthDate", "SecondSmoker",
        "TermYears", "Frequency", "PolicyMinimumAdjustmentGbp", "AnnualGbp", "RegularInstalmentGbp",
        "LastInstalmentGbp", "ChangedBy", "EventID", "DateModified"
    )
    SELECT ("Quote").*, event_id, transaction_timestamp();

    INSERT INTO pas."QuotationBenefit" (
        "QuoteId", "BenefitCode", "CoverBand", "CoverGbp", "AnnualRate", "BaseGbp",
        "MedicalLoadingGbp", "OccupationalLoadingGbp", "FeeGbp", "MinimumAdjustmentGbp",
        "TotalGbp", "ChangedBy", "DateModified"
    )
    SELECT c."ScenarioId", c."BenefitCode", c."CoverBand", c."CoverGbp", b."AnnualRate", b."BaseGbp",
           b."MedicalLoadingGbp", b."OccupationalLoadingGbp", b."FeeGbp", b."MinimumAdjustmentGbp",
           b."TotalGbp", actor, transaction_timestamp()
      FROM unnest("Covers") c
      JOIN unnest("Benefits") b USING ("ScenarioId", "BenefitCode")
     WHERE c."ScenarioId" = "Quote"."QuoteId";

    GET DIAGNOSTICS inserted = ROW_COUNT;
    IF inserted = 0 OR inserted <> cardinality("Covers") OR inserted <> cardinality("Benefits") THEN
        RAISE EXCEPTION 'Unmatched quote benefit rows' USING ERRCODE = '23514';
    END IF;

    CALL pas."Audit_i"(event_id, record_key, 'Reference', NULL, "Quote"."Reference");
    CALL pas."Audit_i"(event_id, record_key, 'ProductVersionId', NULL, "Quote"."ProductVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'RateVersionId', NULL, "Quote"."RateVersionId"::text);
    CALL pas."Audit_i"(event_id, record_key, 'FormulaVersionId', NULL, "Quote"."FormulaVersionId"::text);
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."Quotation_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Quotation_u" TO pas_api;
