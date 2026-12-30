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
