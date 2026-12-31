-- PAS-62 expands both live and archived records without rewriting existing rows.
ALTER TABLE pas."Approval" ADD COLUMN "Reason" text;
ALTER TABLE pas."Approval_A" ADD COLUMN "Reason" text;

-- Retire the old signature so every write supplies the decision metadata.
DROP PROCEDURE pas."Approval_u"(text, uuid, bigint, text, text, text, text, numeric, text);
DROP PROCEDURE pas."Approval_f"(uuid);
