DO $$
DECLARE
    seed pas."Event";
BEGIN
    LOCK TABLE pas."Role" IN SHARE ROW EXCLUSIVE MODE;
    FOR seed IN
        SELECT * FROM pas."Event" WHERE "RequestID" IN ('customer-seed-Staff', 'customer-seed-System Administrator')
    LOOP
        UPDATE pas."Role" r
           SET "Revision" = a."Revision", "Permissions" = a."Permissions", "EventID" = a."EventID",
               "ChangedBy" = a."ChangedBy", "DateModified" = a."DateModified"
          FROM pas."Role_A" a
         WHERE r."Name" = a."Name" AND r."EventID" = seed."EventID"
           AND a."ReplacedBy" = seed."EventID";
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Refusing rollback of a modified customer role';
        END IF;
        DELETE FROM pas."Role_A" WHERE "ReplacedBy" = seed."EventID";
        DELETE FROM pas."Audit" WHERE "EventID" = seed."EventID";
        DELETE FROM pas."Event" WHERE "EventID" = seed."EventID";
    END LOOP;
END $$;
