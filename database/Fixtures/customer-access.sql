DO $$
DECLARE
    template pas."Role";
    permissions text[];
BEGIN
    FOR template IN
        SELECT * FROM pas."Role" WHERE "Name" IN ('Staff', 'System Administrator') FOR UPDATE
    LOOP
        permissions := ARRAY(
            SELECT DISTINCT grant_name FROM unnest(template."Permissions" ||
                ARRAY['customers.fetch', 'customers.edit']) grant_name ORDER BY grant_name
        );
        CALL pas."Role_u"('customer-seed-' || template."Name", 'demo', 'update',
            template."Name", template."Revision", permissions);
    END LOOP;
END $$;
