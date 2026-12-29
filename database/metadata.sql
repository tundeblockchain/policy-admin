-- Preserve the event contract and existing timestamps without dual writes.
ALTER TABLE pas."Event"
  ADD CONSTRAINT "NonBlankActor" CHECK ("Actor" ~ '[^[:space:]]'),
  ADD COLUMN "ChangedBy" text GENERATED ALWAYS AS ("Actor") STORED NOT NULL,
  ADD COLUMN "DateModified" timestamptz GENERATED ALWAYS AS ("ProcessedAt") STORED NOT NULL;

ALTER TABLE pas."Profile" ADD COLUMN "ChangedBy" text, ADD COLUMN "DateModified" timestamptz;
UPDATE pas."Profile" AS target
SET "ChangedBy" = ev."ChangedBy", "DateModified" = ev."DateModified"
FROM pas."Event" ev WHERE target."EventID" = ev."EventID";
ALTER TABLE pas."Profile" ALTER COLUMN "ChangedBy" SET NOT NULL, ALTER COLUMN "DateModified" SET NOT NULL;

ALTER TABLE pas."Profile_A" ADD COLUMN "ChangedBy" text, ADD COLUMN "DateModified" timestamptz;
UPDATE pas."Profile_A" AS target
SET "ChangedBy" = ev."ChangedBy", "DateModified" = ev."DateModified"
FROM pas."Event" ev WHERE target."EventID" = ev."EventID";
ALTER TABLE pas."Profile_A" ALTER COLUMN "ChangedBy" SET NOT NULL, ALTER COLUMN "DateModified" SET NOT NULL;

ALTER TABLE pas."Audit" ADD COLUMN "ChangedBy" text, ADD COLUMN "DateModified" timestamptz;
UPDATE pas."Audit" AS target
SET "ChangedBy" = ev."ChangedBy", "DateModified" = ev."DateModified"
FROM pas."Event" ev WHERE target."EventID" = ev."EventID";
ALTER TABLE pas."Audit" ALTER COLUMN "ChangedBy" SET NOT NULL, ALTER COLUMN "DateModified" SET NOT NULL;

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
  INSERT INTO pas."Event" ("RequestID","Actor","Operation")
  VALUES (request_id,actor,operation) RETURNING "EventID" INTO e;
  IF operation='insert' THEN
    IF expected IS NOT NULL THEN RAISE EXCEPTION 'Insert cannot have an expected revision'; END IF;
    INSERT INTO pas."Profile" VALUES (uid,display_name,roles,permissions,brokerage,coalesce(enabled,true),e,e,actor,transaction_timestamp())
    RETURNING * INTO current_row;
  ELSIF operation='update' THEN
    SELECT * INTO STRICT prior FROM pas."Profile" WHERE "UID"=uid FOR UPDATE;
    IF prior."Revision" IS DISTINCT FROM expected THEN RAISE EXCEPTION 'Stale revision'; END IF;
    INSERT INTO pas."Profile_A" ("UID","DisplayName","Roles","Permissions","BrokerageID",
    "Enabled","Revision","EventID","ChangedBy","DateModified","ReplacedBy")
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
  INSERT INTO pas."Event" ("RequestID","Actor","Operation")
  VALUES (request_id,actor,'delete') RETURNING "EventID" INTO e;
  SELECT * INTO STRICT prior FROM pas."Profile" WHERE "UID"=uid FOR UPDATE;
  IF prior."Revision" IS DISTINCT FROM expected THEN RAISE EXCEPTION 'Stale revision'; END IF;
  INSERT INTO pas."Profile_A" ("UID","DisplayName","Roles","Permissions","BrokerageID",
    "Enabled","Revision","EventID","ChangedBy","DateModified","ReplacedBy")
    SELECT prior.*, e;
  DELETE FROM pas."Profile" WHERE "UID"=uid;
  CALL pas."Audit_i"(e,uid,to_jsonb(prior),NULL);
END $$;
