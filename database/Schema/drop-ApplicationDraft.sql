DO $$
BEGIN
    LOCK TABLE pas."ApplicationDraft" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."ApplicationDraft") THEN
        RAISE EXCEPTION 'Refusing to discard application drafts';
    END IF;
END $$;

DROP PROCEDURE pas."ApplicationDraft_u", pas."ApplicationDraft_f";
DROP TABLE pas."ApplicationDraft";
