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

REVOKE EXECUTE ON PROCEDURE pas."Role_f",pas."Role_u",pas."Role_d" FROM PUBLIC;
