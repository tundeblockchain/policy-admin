-- Never re-enable legacy grants after access changes.
DO $$
BEGIN
  IF EXISTS (SELECT FROM pas."Role") OR EXISTS (SELECT FROM pas."Role_A") THEN
    RAISE EXCEPTION 'Refusing access rollback with role data. Restore or repair forward.';
  END IF;
END $$;
DROP PROCEDURE pas."Access_f", pas."UserRoles_u", pas."Role_u", pas."Role_d", pas."Role_f";
CREATE OR REPLACE PROCEDURE pas."Profile_f"(uid text, OUT profile jsonb)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog AS $$
BEGIN
  SELECT jsonb_build_object('displayName',"DisplayName",'roles',"Roles",
    'permissions',"Permissions",'brokerageId',"BrokerageID")
  INTO profile FROM pas."Profile" WHERE "UID"=uid AND "Enabled";
END $$;
