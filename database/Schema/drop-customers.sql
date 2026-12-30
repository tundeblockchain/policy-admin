DO $$
BEGIN
    LOCK TABLE pas."Customer" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."Customer") OR EXISTS (SELECT FROM pas."Customer_A") THEN
        RAISE EXCEPTION 'Rollback requires empty customer storage';
    END IF;
END $$;
DROP PROCEDURE pas."Customer_f", pas."CustomerSearch_f", pas."CustomerNumber_f",
    pas."Customer_u", pas."CustomerAddress_u";
DROP TABLE pas."CustomerAddress_A", pas."CustomerAddress", pas."Customer_A", pas."Customer";
DROP SEQUENCE pas."CustomerNumber";
