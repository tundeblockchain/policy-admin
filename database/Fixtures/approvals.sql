-- Synthetic roles only. Keep all administrator edits to existing grants.
DO $$
DECLARE
    template pas."Role";
    additions text[];
BEGIN
    FOR template IN SELECT * FROM pas."Role" WHERE "Name" IN ('Staff', 'System Administrator')
    LOOP
        additions := ARRAY['approvals.fetch', CASE WHEN template."Name" = 'Staff'
            THEN 'approvals.approve' ELSE 'approvals.submit' END];
        CALL pas."Role_u"(
            'seed-approval-' || template."Name", 'demo', 'update', template."Name",
            template."Revision", template."Permissions" || additions
        );
    END LOOP;
END $$;
