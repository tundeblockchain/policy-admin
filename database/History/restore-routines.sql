CREATE OR REPLACE PROCEDURE pas."Audit_i"(e bigint, uid text, prior jsonb, next_row jsonb)
LANGUAGE sql AS $$
  INSERT INTO pas."Audit"
  SELECT e, uid, key, prior->key, next_row->key, ev."ChangedBy", ev."DateModified"
  FROM jsonb_object_keys(coalesce(prior,next_row)) AS key
  CROSS JOIN pas."Event" ev
  WHERE ev."EventID"=e AND key IN ('DisplayName','Roles','Permissions','BrokerageID','Enabled')
    AND prior->key IS DISTINCT FROM next_row->key;
$$;
CREATE OR REPLACE PROCEDURE pas."Profile_u"(request_id text, actor text, operation text, uid text,
  expected bigint, display_name text, roles text[], permissions text[], brokerage text,
  enabled boolean DEFAULT NULL)
LANGUAGE plpgsql SET search_path = pg_catalog AS $$
DECLARE
  e bigint;
  prior pas."Profile";
  current_row pas."Profile";
BEGIN
  PERFORM pg_advisory_xact_lock(24);
  INSERT INTO pas."Event" ("RequestID","Actor","Operation")
  VALUES (request_id,actor,operation) RETURNING "EventID" INTO e;
  IF operation='insert' THEN
    IF expected IS NOT NULL THEN RAISE EXCEPTION 'Insert cannot have an expected revision'; END IF;
    INSERT INTO pas."Profile" ("UID","DisplayName","Roles","Permissions","BrokerageID",
      "Enabled","Revision","EventID","ChangedBy","DateModified")
    VALUES (uid,display_name,roles,permissions,brokerage,coalesce(enabled,true),e,e,actor,transaction_timestamp())
    RETURNING * INTO current_row;
  ELSIF operation='update' THEN
    SELECT * INTO STRICT prior FROM pas."Profile" WHERE "UID"=uid FOR UPDATE;
    IF prior."Revision" IS DISTINCT FROM expected THEN RAISE EXCEPTION 'Stale revision'; END IF;
    INSERT INTO pas."Profile_A" ("UID","DisplayName","Roles","Permissions","BrokerageID",
    "Enabled","Revision","EventID","ChangedBy","DateModified","Username","ReplacedBy")
    SELECT prior.*, e;
    UPDATE pas."Profile" SET "DisplayName"=display_name,"Roles"=roles,
      "Permissions"=permissions,"BrokerageID"=brokerage,"Enabled"=coalesce(enabled,prior."Enabled"),
      "Revision"=e,"EventID"=e,"ChangedBy"=actor,"DateModified"=transaction_timestamp()
    WHERE "UID"=uid RETURNING * INTO current_row;
  ELSE RAISE EXCEPTION 'Invalid write operation';
  END IF;
  CALL pas."Audit_i"(e,uid,to_jsonb(prior),to_jsonb(current_row));
END $$;
CREATE OR REPLACE PROCEDURE pas."Profile_d"(request_id text, actor text, uid text, expected bigint)
LANGUAGE plpgsql SET search_path = pg_catalog AS $$
DECLARE
  e bigint;
  prior pas."Profile";
BEGIN
  PERFORM pg_advisory_xact_lock(24);
  INSERT INTO pas."Event" ("RequestID","Actor","Operation")
  VALUES (request_id,actor,'delete') RETURNING "EventID" INTO e;
  SELECT * INTO STRICT prior FROM pas."Profile" WHERE "UID"=uid FOR UPDATE;
  IF prior."Revision" IS DISTINCT FROM expected THEN RAISE EXCEPTION 'Stale revision'; END IF;
  INSERT INTO pas."Profile_A" ("UID","DisplayName","Roles","Permissions","BrokerageID",
    "Enabled","Revision","EventID","ChangedBy","DateModified","Username","ReplacedBy")
    SELECT prior.*, e;
  DELETE FROM pas."Profile" WHERE "UID"=uid;
  CALL pas."Audit_i"(e,uid,to_jsonb(prior),NULL);
END $$;
CREATE PROCEDURE pas."Role_f"(role_name text, OUT result jsonb)
LANGUAGE sql SET search_path = pg_catalog AS $$
  SELECT jsonb_build_object('name',"Name",'permissions',"Permissions",'revision',"Revision")
  FROM pas."Role" WHERE "Name"=role_name;
$$;
CREATE PROCEDURE pas."Role_u"(request_id text, actor text, operation text,
  role_name text, expected bigint, grants text[])
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog AS $$
DECLARE
  e bigint;
  prior pas."Role";
  current_row pas."Role";
BEGIN
  PERFORM pg_advisory_xact_lock(24);
  IF grants IS NULL OR cardinality(grants) <> (
    SELECT count(DISTINCT g) FROM unnest(grants) g WHERE g ~ '[^[:space:]]' AND g=btrim(g)
  ) THEN RAISE EXCEPTION 'Invalid grants' USING ERRCODE='23514'; END IF;
  INSERT INTO pas."Event" ("RequestID","Actor","Operation")
  VALUES (request_id,actor,'role.' || operation) RETURNING "EventID" INTO e;
  IF operation='insert' THEN
    IF expected IS NOT NULL THEN RAISE EXCEPTION 'Insert cannot have an expected revision'; END IF;
    INSERT INTO pas."Role" VALUES (role_name,grants,e,e,actor,transaction_timestamp())
    RETURNING * INTO current_row;
  ELSIF operation='update' THEN
    SELECT * INTO STRICT prior FROM pas."Role" WHERE "Name"=role_name FOR UPDATE;
    IF prior."Revision" IS DISTINCT FROM expected THEN RAISE EXCEPTION 'Stale revision'; END IF;
    INSERT INTO pas."Role_A" SELECT prior.*, e;
    UPDATE pas."Role" SET "Permissions"=grants,"Revision"=e,"EventID"=e,
      "ChangedBy"=actor,"DateModified"=transaction_timestamp()
    WHERE "Name"=role_name RETURNING * INTO current_row;
  ELSE RAISE EXCEPTION 'Invalid write operation';
  END IF;
  CALL pas."Audit_i"(e,'role:' || role_name,to_jsonb(prior),to_jsonb(current_row));
END $$;
CREATE PROCEDURE pas."Role_d"(request_id text, actor text, role_name text, expected bigint)
LANGUAGE plpgsql SET search_path = pg_catalog AS $$
DECLARE
  e bigint;
  prior pas."Role";
BEGIN
  PERFORM pg_advisory_xact_lock(24);
  SELECT * INTO STRICT prior FROM pas."Role" WHERE "Name"=role_name FOR UPDATE;
  IF prior."Revision" IS DISTINCT FROM expected THEN RAISE EXCEPTION 'Stale revision'; END IF;
  IF EXISTS (SELECT FROM pas."Profile" p WHERE role_name=ANY(p."Roles")) THEN
    RAISE EXCEPTION 'Role still assigned' USING ERRCODE='23503';
  END IF;
  INSERT INTO pas."Event" ("RequestID","Actor","Operation")
  VALUES (request_id,actor,'role.delete') RETURNING "EventID" INTO e;
  INSERT INTO pas."Role_A" SELECT prior.*, e;
  DELETE FROM pas."Role" WHERE "Name"=role_name;
  CALL pas."Audit_i"(e,'role:' || role_name,to_jsonb(prior),NULL);
END $$;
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
REVOKE EXECUTE ON ALL ROUTINES IN SCHEMA pas FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Profile_f", pas."Access_f", pas."UserRoles_u", pas."Role_u" TO pas_api;
