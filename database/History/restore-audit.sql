DROP PROCEDURE pas."Audit_i",
               pas."Profile_u",
               pas."Profile_d",
               pas."Role_f",
               pas."Role_u",
               pas."Role_d",
               pas."Profile_f",
               pas."Access_f",
               pas."UserRoles_u";

CREATE FUNCTION pg_temp.audit_value(field_name text, value text) RETURNS jsonb
LANGUAGE sql IMMUTABLE STRICT AS $$
    SELECT CASE WHEN field_name IN ('Roles', 'Permissions') THEN to_jsonb(value::text[])
                WHEN field_name = 'Enabled' THEN to_jsonb(value::boolean)
                ELSE to_jsonb(value)
           END;
$$;
ALTER TABLE pas."Audit"
    ALTER COLUMN "Before" TYPE jsonb USING pg_temp.audit_value("Field", "Before"),
    ALTER COLUMN "After" TYPE jsonb USING pg_temp.audit_value("Field", "After");

UPDATE pas."Audit" a
   SET "Before" = CASE WHEN e."Operation" <> 'insert' THEN coalesce(a."Before", 'null'::jsonb) ELSE a."Before" END,
       "After"  = CASE WHEN e."Operation" <> 'delete' THEN coalesce(a."After",  'null'::jsonb) ELSE a."After" END
  FROM pas."Event" e
 WHERE a."EventID" = e."EventID" AND a."Field" = 'BrokerageID';
DROP FUNCTION pg_temp.audit_value(text, text);
