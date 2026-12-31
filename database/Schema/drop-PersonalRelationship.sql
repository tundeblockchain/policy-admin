LOCK TABLE pas."PersonalRelationship", pas."PersonalRelationship_A" IN ACCESS EXCLUSIVE MODE;
DO $$
BEGIN
    IF EXISTS (SELECT FROM pas."PersonalRelationship") OR EXISTS (SELECT FROM pas."PersonalRelationship_A") THEN
        RAISE EXCEPTION 'Refusing to discard personal relationships';
    END IF;
END
$$;
DROP PROCEDURE pas."CustomerMergeLinks_u";
ALTER PROCEDURE pas."CustomerMergeExistingLinks_u" RENAME TO "CustomerMergeLinks_u";
DROP PROCEDURE pas."PersonalRelationship_f", pas."PersonalRelationship_u";
DROP TYPE pas.personalrelationship_result;
DROP TABLE pas."PersonalRelationship_A", pas."PersonalRelationship";
