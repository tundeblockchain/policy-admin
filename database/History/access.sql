-- Only role grants contribute permissions. Legacy profile arrays are ignored.
CREATE OR REPLACE PROCEDURE pas."Profile_f"(uid text, OUT profile jsonb)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog AS $$
BEGIN
  SELECT jsonb_build_object('displayName',p."DisplayName",'roles',p."Roles",
    'permissions', ARRAY(
      SELECT DISTINCT g FROM pas."Role" r CROSS JOIN LATERAL unnest(r."Permissions") g
      WHERE r."Name"=ANY(p."Roles") ORDER BY g
    ),'brokerageId',p."BrokerageID")
  INTO profile FROM pas."Profile" p WHERE p."UID"=uid AND p."Enabled";
END $$;

CREATE PROCEDURE pas."Access_f"(OUT access_data jsonb)
LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog AS $$
  SELECT jsonb_build_object(
    'users', ARRAY(SELECT jsonb_build_object(
      'uid',"UID",'username',coalesce("Username",''),'displayName',"DisplayName",
      'roles',"Roles",'brokerageId',"BrokerageID",'active',"Enabled",'revision',"Revision")
      FROM pas."Profile" ORDER BY "UID"),
    'roles', ARRAY(SELECT jsonb_build_object(
      'name',"Name",'permissions',"Permissions",'revision',"Revision")
      FROM pas."Role" ORDER BY "Name")
  );
$$;

CREATE PROCEDURE pas."UserRoles_u"(request_id text, actor text, uid text, expected bigint,
  roles text[], enabled boolean)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog AS $$
DECLARE
  prior pas."Profile";
BEGIN
  PERFORM pg_advisory_xact_lock(24);
  SELECT * INTO STRICT prior FROM pas."Profile" WHERE "UID"=uid FOR UPDATE;
  IF enabled IS NULL OR roles IS NULL OR
      cardinality(roles) <> (SELECT count(DISTINCT r) FROM unnest(roles) r)
  THEN RAISE EXCEPTION 'Invalid assignment' USING ERRCODE='23514'; END IF;
  IF cardinality(roles) <> (SELECT count(*) FROM pas."Role" WHERE "Name"=ANY(roles))
  THEN RAISE EXCEPTION 'Unknown role' USING ERRCODE='23503'; END IF;
  CALL pas."Profile_u"(request_id,actor,'update',uid,expected,prior."DisplayName",
    roles,'{}'::text[],prior."BrokerageID",enabled);
END $$;

REVOKE EXECUTE ON PROCEDURE pas."Access_f", pas."UserRoles_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Access_f", pas."UserRoles_u", pas."Role_u" TO pas_api;
