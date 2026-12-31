DO $$
BEGIN
    LOCK TABLE pas."AuthorityLimit", pas."AuthorityLimit_A" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."AuthorityLimit") OR EXISTS (SELECT FROM pas."AuthorityLimit_A") THEN
        RAISE EXCEPTION 'Refusing to discard saved authority limits';
    END IF;
END
$$;
DROP PROCEDURE pas."AuthorityLimit_f", pas."AuthorityLimit_u";
DROP TABLE pas."AuthorityLimit_A", pas."AuthorityLimit";
