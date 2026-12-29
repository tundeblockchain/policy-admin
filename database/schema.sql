CREATE SCHEMA pas;
CREATE ROLE pas_api NOLOGIN;
REVOKE ALL ON SCHEMA pas FROM PUBLIC;
GRANT USAGE ON SCHEMA pas TO pas_api;

CREATE TABLE pas."Event" (
  "EventID" bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
  "RequestID" text UNIQUE NOT NULL,
  "Actor" text NOT NULL,
  "Operation" text NOT NULL,
  "ProcessedAt" timestamptz NOT NULL DEFAULT transaction_timestamp()
);
CREATE TABLE pas."Profile" (
  "UID" text PRIMARY KEY,
  "DisplayName" text NOT NULL,
  "Roles" text[] NOT NULL,
  "Permissions" text[] NOT NULL,
  "BrokerageID" text,
  "Enabled" boolean NOT NULL,
  "Revision" bigint NOT NULL,
  "EventID" bigint NOT NULL REFERENCES pas."Event"
);
CREATE TABLE pas."Profile_A" (
  LIKE pas."Profile",
  "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
  PRIMARY KEY ("UID","EventID"),
  FOREIGN KEY ("EventID") REFERENCES pas."Event"
);
CREATE TABLE pas."Audit" (
  "EventID" bigint NOT NULL REFERENCES pas."Event",
  "UID" text NOT NULL,
  "Field" text NOT NULL,
  "Before" jsonb,
  "After" jsonb,
  PRIMARY KEY ("EventID","UID","Field")
);
CREATE PROCEDURE pas."Audit_i"(e bigint, uid text, prior jsonb, next_row jsonb)
LANGUAGE sql AS $$
  INSERT INTO pas."Audit"
  SELECT e, uid, key, prior->key, next_row->key
  FROM jsonb_object_keys(coalesce(prior,next_row)) AS key
  WHERE key IN ('DisplayName','Roles','Permissions','BrokerageID','Enabled')
    AND prior->key IS DISTINCT FROM next_row->key;
$$;

CREATE PROCEDURE pas."Profile_f"(uid text, OUT profile jsonb)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog AS $$
BEGIN
  SELECT jsonb_build_object('displayName',"DisplayName",'roles',"Roles",
    'permissions',"Permissions",'brokerageId',"BrokerageID")
  INTO profile FROM pas."Profile" WHERE "UID"=uid AND "Enabled";
END $$;

CREATE PROCEDURE pas."Profile_u"(request_id text, actor text, operation text, uid text,
  expected bigint, display_name text, roles text[], permissions text[], brokerage text,
  enabled boolean DEFAULT NULL)
LANGUAGE plpgsql SET search_path = pg_catalog AS $$
DECLARE
  e bigint;
  prior pas."Profile";
  current_row pas."Profile";
BEGIN
  INSERT INTO pas."Event" ("RequestID","Actor","Operation")
  VALUES (request_id,actor,operation) RETURNING "EventID" INTO e;
  IF operation='insert' THEN
    IF expected IS NOT NULL THEN RAISE EXCEPTION 'Insert cannot have an expected revision'; END IF;
    INSERT INTO pas."Profile" VALUES (uid,display_name,roles,permissions,brokerage,coalesce(enabled,true),e,e)
    RETURNING * INTO current_row;
  ELSIF operation='update' THEN
    SELECT * INTO STRICT prior FROM pas."Profile" WHERE "UID"=uid FOR UPDATE;
    IF prior."Revision" IS DISTINCT FROM expected THEN RAISE EXCEPTION 'Stale revision'; END IF;
    INSERT INTO pas."Profile_A" SELECT prior.*, e;
    UPDATE pas."Profile" SET "DisplayName"=display_name,"Roles"=roles,
      "Permissions"=permissions,"BrokerageID"=brokerage,"Enabled"=coalesce(enabled,prior."Enabled"),
      "Revision"=e,"EventID"=e
    WHERE "UID"=uid RETURNING * INTO current_row;
  ELSE RAISE EXCEPTION 'Invalid write operation';
  END IF;
  CALL pas."Audit_i"(e,uid,to_jsonb(prior),to_jsonb(current_row));
END $$;

CREATE PROCEDURE pas."Profile_d"(request_id text, actor text, uid text, expected bigint)
LANGUAGE plpgsql SET search_path = pg_catalog AS $$
DECLARE
  e bigint;
  prior pas."Profile";
BEGIN
  INSERT INTO pas."Event" ("RequestID","Actor","Operation")
  VALUES (request_id,actor,'delete') RETURNING "EventID" INTO e;
  SELECT * INTO STRICT prior FROM pas."Profile" WHERE "UID"=uid FOR UPDATE;
  IF prior."Revision" IS DISTINCT FROM expected THEN RAISE EXCEPTION 'Stale revision'; END IF;
  INSERT INTO pas."Profile_A" SELECT prior.*, e;
  DELETE FROM pas."Profile" WHERE "UID"=uid;
  CALL pas."Audit_i"(e,uid,to_jsonb(prior),NULL);
END $$;
REVOKE EXECUTE ON ALL ROUTINES IN SCHEMA pas FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Profile_f"(text) TO pas_api;
