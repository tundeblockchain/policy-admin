/*
 * Description: Fetch immutable quotation snapshots, latest first, with ordered actions and linked evidence.
 * Parameters: BrokerageId and AssignedSubject are optional exact filters supplied by the service.
 *             Quotes is an empty typed array when nothing matches. Legacy quotes have null revision data.
 * Amendments:
 *   2027-01-01 PAS-23 / PAS-25 Initial history read.
 */
CREATE PROCEDURE pas."Quotation_f"(
    IN "BrokerageId" text,
    IN "AssignedSubject" text,
    OUT "Quotes" pas.stored_quote_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
DECLARE
    broker_id ALIAS FOR "BrokerageId";
    subject_id ALIAS FOR "AssignedSubject";
BEGIN
    SELECT ARRAY(
        SELECT ROW(
            ROW(q."QuoteId", q."Reference", q."ProductVersionId", q."RateVersionId", q."FormulaVersionId",
                q."BrokerageId", q."AssignedSubject", q."FirstCustomerReference", q."SecondCustomerReference",
                q."ProposedStartDate", q."FirstBirthDate", q."FirstSmoker", q."SecondBirthDate", q."SecondSmoker",
                q."TermYears", q."Frequency", q."PolicyMinimumAdjustmentGbp", q."AnnualGbp",
                q."RegularInstalmentGbp", q."LastInstalmentGbp", q."ChangedBy")::pas.quote_input,
            detail.covers, detail.benefits,
            q."DateModified", r."ExpiresAt", r."ParentId", r."Relation",
            ARRAY(
                SELECT ROW(a."QuoteId", a."Action", a."ApplicationReference",
                           a."DateModified", a."ChangedBy")::pas.quote_action_result
                  FROM pas."QuoteAction" a
                 WHERE a."QuoteId" = q."QuoteId"
                 ORDER BY a."EventID"
            )
        )::pas.stored_quote_result
          FROM pas."Quotation" q
          LEFT JOIN pas."QuoteRevision" r ON r."QuoteId" = q."QuoteId"
          CROSS JOIN LATERAL (
              SELECT array_agg(ROW(b."QuoteId", b."BenefitCode", b."CoverBand", b."CoverGbp")
                         ::pas.simulation_cover ORDER BY b."BenefitCode") AS covers,
                     array_agg(ROW(b."QuoteId", false, b."BenefitCode", b."AnnualRate", b."BaseGbp",
                         b."MedicalLoadingGbp", b."OccupationalLoadingGbp", b."FeeGbp",
                         b."MinimumAdjustmentGbp", b."TotalGbp")
                         ::pas.simulation_benefit ORDER BY b."BenefitCode") AS benefits
                FROM pas."QuotationBenefit" b
               WHERE b."QuoteId" = q."QuoteId"
          ) detail
         WHERE (broker_id IS NULL OR q."BrokerageId" = broker_id)
           AND (subject_id IS NULL OR q."AssignedSubject" = subject_id)
         ORDER BY q."EventID" DESC
    ) INTO "Quotes";
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."Quotation_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Quotation_f" TO pas_api;
