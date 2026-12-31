-- PAS-27 cannot represent decision reasons or the expanded workflow.
DO $$
BEGIN
    LOCK TABLE pas."Approval", pas."Approval_A" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (
        SELECT FROM pas."Approval" WHERE "Reason" IS NOT NULL OR "Status" NOT IN ('Pending', 'Approved')
        UNION ALL
        SELECT FROM pas."Approval_A" WHERE "Reason" IS NOT NULL OR "Status" NOT IN ('Pending', 'Approved')
    ) THEN
        RAISE EXCEPTION 'Refusing rollback of approval decision history';
    END IF;
END
$$;

DROP PROCEDURE pas."Approval_u"(text, uuid, bigint, text, text, text, text, numeric, text, text, text, text);
DROP PROCEDURE pas."Approval_f"(uuid);
ALTER TABLE pas."Approval_A" DROP COLUMN "Reason";
ALTER TABLE pas."Approval" DROP COLUMN "Reason";
