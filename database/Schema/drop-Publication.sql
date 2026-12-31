-- Keep the previous procedure signatures on empty rollback. Use forward repair for recorded decisions.
DO $$
BEGIN
    LOCK TABLE pas."Publication", pas."Publication_A" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."Publication") OR EXISTS (SELECT FROM pas."Publication_A") THEN
        RAISE EXCEPTION 'Refusing to remove publication history';
    END IF;
END $$;

DROP PROCEDURE pas."ProductVersion_f", pas."RateVersion_f";
DROP PROCEDURE pas."Publication_f", pas."Publication_u", pas."PublicationRates_f";
DROP TYPE pas.publication_result, pas.publication_rate_result;
DROP TABLE pas."Publication_A", pas."Publication";
