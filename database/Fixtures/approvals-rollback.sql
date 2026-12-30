DO $$
DECLARE
    seed bigint;
BEGIN
    LOCK TABLE pas."Approval", pas."Role" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."Approval") THEN
        RAISE EXCEPTION 'Refusing rollback with approval history';
    END IF;

    FOR seed IN SELECT "EventID" FROM pas."Event"
        WHERE "RequestID" IN ('seed-approval-Staff', 'seed-approval-System Administrator')
    LOOP
        UPDATE pas."Role" r
           SET "Permissions" = a."Permissions", "Revision" = a."Revision",
               "EventID" = a."EventID", "ChangedBy" = a."ChangedBy", "DateModified" = a."DateModified"
          FROM pas."Role_A" a
         WHERE r."Name" = a."Name" AND a."ReplacedBy" = seed AND r."EventID" = seed;
        IF NOT FOUND THEN
            RAISE EXCEPTION 'Refusing rollback after demo role edits';
        END IF;
        DELETE FROM pas."Role_A" WHERE "ReplacedBy" = seed;
        DELETE FROM pas."Audit" WHERE "EventID" = seed;
        DELETE FROM pas."Event" WHERE "EventID" = seed;
    END LOOP;
END $$;
DROP PROCEDURE pas."Approval_f", pas."Approval_u";
DROP TABLE pas."Approval_A", pas."Approval";
