DO $$
BEGIN
    LOCK TABLE pas."UnderwritingAction" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."UnderwritingAction") THEN
        RAISE EXCEPTION 'Refusing to discard underwriting history';
    END IF;
END $$;

DROP PROCEDURE pas."UnderwritingAction_u", pas."UnderwritingAction_f", pas."EvidenceContent_f";
DROP TABLE pas."UnderwritingLoading", pas."UnderwritingTerm", pas."EvidenceContent", pas."UnderwritingAction";
DROP TYPE pas.underwriting_action, pas.underwriting_loading, pas.underwriting_term;
