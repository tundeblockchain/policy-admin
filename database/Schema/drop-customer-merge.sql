DO $$
BEGIN
    LOCK TABLE pas."CustomerMerge", pas."CustomerMerge_A", pas."CustomerAlias", pas."CustomerAlias_A"
        IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."CustomerMerge") OR EXISTS (SELECT FROM pas."CustomerMerge_A")
       OR EXISTS (SELECT FROM pas."CustomerAlias") OR EXISTS (SELECT FROM pas."CustomerAlias_A") THEN
        RAISE EXCEPTION 'Refusing to discard customer merge decisions or aliases';
    END IF;
END
$$;
DROP PROCEDURE pas."CustomerMergeDecision_u", pas."CustomerMergeLinks_u", pas."CustomerMergeDetails_u",
               pas."CustomerMerge_u", pas."CustomerMerge_f";
DROP TABLE pas."CustomerMerge_A", pas."CustomerMerge", pas."CustomerAlias_A", pas."CustomerAlias";
