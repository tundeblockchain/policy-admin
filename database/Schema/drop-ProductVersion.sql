-- Recover populated environments from backup or with a forward repair.
DO $$
BEGIN
    LOCK TABLE pas."ProductVersion" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."ProductVersion") THEN
        RAISE EXCEPTION 'Refusing to remove stored ProductVersion snapshots';
    END IF;
END $$;

DROP PROCEDURE pas."ProductVersion_f", pas."ProductVersion_u";
DROP TABLE pas."ProductVersion";
DROP TYPE pas.product_version_result;
