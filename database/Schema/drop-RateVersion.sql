-- Recover populated environments from backup or with a forward repair.
DO $$
BEGIN
    LOCK TABLE pas."RateVersion" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."RateVersion") THEN
        RAISE EXCEPTION 'Refusing to remove stored RateVersion snapshots';
    END IF;
END $$;

DROP PROCEDURE pas."RateVersion_f", pas."RateVersion_u";
DROP TABLE pas."Rate";
DROP TABLE pas."RateVersion";
