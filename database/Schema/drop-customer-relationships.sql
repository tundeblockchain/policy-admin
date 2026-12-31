DO $$
BEGIN
    LOCK TABLE pas."CustomerRelationship", pas."CustomerRelationship_A" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."CustomerRelationship") OR EXISTS (SELECT FROM pas."CustomerRelationship_A") THEN
        RAISE EXCEPTION 'Refusing to discard customer relationships';
    END IF;
END
$$;
DROP PROCEDURE pas."CustomerRelationship_f";
DROP TABLE pas."CustomerRelationship_A", pas."CustomerRelationship";
