-- Historical bridge only. Reject an incomplete legacy upgrade before replacing routines.
DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM databasechangelog WHERE id = '005-role-access' AND author = 'pas') THEN
        RAISE EXCEPTION 'Complete the legacy migrations before upgrading';
    END IF;
END $$;

DROP PROCEDURE pas."Audit_i",
               pas."Profile_u",
               pas."Profile_d",
               pas."Role_f",
               pas."Role_u",
               pas."Role_d",
               pas."Profile_f",
               pas."Access_f",
               pas."UserRoles_u";

CREATE FUNCTION pg_temp.audit_text(value jsonb) RETURNS text
LANGUAGE sql IMMUTABLE STRICT AS $$
    SELECT CASE WHEN jsonb_typeof(value) = 'array'
                THEN ARRAY(SELECT jsonb_array_elements_text(value))::text
                ELSE value #>> '{}'
           END;
$$;
ALTER TABLE pas."Audit"
    ALTER COLUMN "Before" TYPE text USING pg_temp.audit_text("Before"),
    ALTER COLUMN "After" TYPE text USING pg_temp.audit_text("After");
DROP FUNCTION pg_temp.audit_text(jsonb);
