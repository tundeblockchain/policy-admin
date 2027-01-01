DO $$
BEGIN
    LOCK TABLE pas."QuoteRevision", pas."QuoteAction" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."QuoteRevision") OR EXISTS (SELECT FROM pas."QuoteAction") THEN
        RAISE EXCEPTION 'Refusing to remove quotation history or application handoffs';
    END IF;
END $$;

DROP PROCEDURE pas."Quotation_f", pas."QuoteRevision_u", pas."QuoteAction_u", pas."ApplicationNumber_f";
DROP TABLE pas."QuoteAction", pas."QuoteRevision";
DROP TYPE pas.stored_quote_result, pas.quote_action_result;
DROP SEQUENCE pas."ApplicationNumber";
