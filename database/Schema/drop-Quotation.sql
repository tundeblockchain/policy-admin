DO $$
BEGIN
    LOCK TABLE pas."Quotation", pas."CoverBand" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."Quotation") OR EXISTS (SELECT FROM pas."CoverBand") THEN
        RAISE EXCEPTION 'Refusing to remove quotation or band history';
    END IF;
END $$;

DROP PROCEDURE pas."Quotation_u", pas."QuotationNumber_f", pas."CoverBand_u", pas."CoverBand_f";
DROP TABLE pas."QuotationBenefit", pas."Quotation", pas."CoverBand";
DROP TYPE pas.quote_input, pas.cover_band_result;
DROP SEQUENCE pas."QuotationNumber";
