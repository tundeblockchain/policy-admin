\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
DO $$
BEGIN
  ASSERT (SELECT count(*) FROM information_schema.columns
    WHERE table_schema='pas' AND column_name IN ('ChangedBy','DateModified')
    AND is_nullable='NO') = 8;
  ASSERT EXISTS (SELECT FROM pas."Profile" p JOIN pas."Event" e USING ("EventID")
    WHERE p."UID"='pas-staff' AND p."ChangedBy"='demo' AND p."DateModified"=e."ProcessedAt");
  BEGIN
    CALL pas."Profile_u"('blank','  ','insert','blank',NULL,'Invalid','{}','{}',NULL);
    RAISE EXCEPTION 'Blank username accepted';
  EXCEPTION WHEN check_violation THEN NULL;
  END;
END $$;
CALL pas."Profile_u"('disabled','tester','insert','inactive',NULL,'Disabled','{}','{}',NULL,false);
CALL pas."Profile_u"('empty','tester','insert','empty',NULL,'Empty','{}','{}',NULL);
SET LOCAL ROLE pas_api;
DO $$
DECLARE profile jsonb;
BEGIN
  CALL pas."Profile_f"('pas-staff',profile);
  ASSERT profile = '{"displayName":"Sam Taylor","roles":["Staff"],"permissions":["dashboard.view","internal.view"],"brokerageId":null}'::jsonb;
  CALL pas."Profile_f"('pas-broker',profile);
  ASSERT profile = '{"displayName":"Alex Morgan","roles":["Broker"],"permissions":["dashboard.view"],"brokerageId":"demo-brokerage-a"}'::jsonb;
  CALL pas."Profile_f"('pas-unmapped',profile);
  ASSERT profile IS NULL;
  CALL pas."Profile_f"('inactive',profile);
  ASSERT profile IS NULL;
  CALL pas."Profile_f"('empty',profile);
  ASSERT profile->'permissions' = '[]'::jsonb AND profile->'roles' = '[]'::jsonb;
  BEGIN
    DELETE FROM pas."Profile" WHERE false;
    RAISE EXCEPTION 'Unexpected direct access';
  EXCEPTION WHEN insufficient_privilege THEN NULL;
  END;
  BEGIN
    CALL pas."Profile_d"('denied','tester','pas-broker',NULL);
    RAISE EXCEPTION 'Unexpected permission to call a write routine';
  EXCEPTION WHEN insufficient_privilege THEN NULL;
  END;
END $$;
RESET ROLE;
DO $$
DECLARE rev bigint;
BEGIN
  CALL pas."Profile_u"('t1','tester','insert','test',NULL,'Initial','{}','{}',NULL);
  ASSERT NOT EXISTS (SELECT FROM pas."Profile_A" WHERE "UID"='test');
  SELECT "Revision" INTO STRICT rev FROM pas."Profile" WHERE "UID"='test';
  BEGIN
    CALL pas."Profile_u"('t2','tester','update','test',rev,NULL,'{}','{}',NULL);
    RAISE EXCEPTION 'Invalid name accepted';
  EXCEPTION WHEN not_null_violation THEN NULL;
  END;
  ASSERT NOT EXISTS (SELECT FROM pas."Profile_A" WHERE "UID"='test');
  ASSERT NOT EXISTS (SELECT FROM pas."Event" WHERE "RequestID"='t2');
  ASSERT EXISTS (SELECT FROM pas."Profile" WHERE "Revision"=rev AND "DisplayName"='Initial');
  ASSERT NOT EXISTS (SELECT FROM pas."Audit" WHERE "UID"='test' AND "EventID"<>rev);
  BEGIN
    CALL pas."Profile_u"('missing','tester','update','absent',rev,'Changed','{}','{}',NULL);
    RAISE EXCEPTION 'Missing profile became an insert';
  EXCEPTION WHEN no_data_found THEN NULL;
  END;
  CALL pas."Profile_u"('t3','editor','update','test',rev,'Changed','{}','{}',NULL);
  ASSERT EXISTS (SELECT FROM pas."Profile" p JOIN pas."Event" e USING ("EventID")
    WHERE p."UID"='test' AND p."ChangedBy"='editor' AND p."DateModified"=e."DateModified");
  ASSERT EXISTS (SELECT FROM pas."Audit" a JOIN pas."Event" e USING ("EventID")
    WHERE e."RequestID"='t3' AND a."Field"='DisplayName'
      AND a."Before"='"Initial"' AND a."After"='"Changed"');
  ASSERT EXISTS (SELECT FROM pas."Profile_A" a JOIN pas."Event" e ON e."EventID"=a."ReplacedBy"
    WHERE a."UID"='test' AND a."EventID"=rev AND e."RequestID"='t3' AND a."DisplayName"='Initial');
  BEGIN
    CALL pas."Profile_d"('stale','tester','test',rev);
    RAISE EXCEPTION 'Stale write succeeded';
  EXCEPTION WHEN raise_exception THEN
    IF SQLERRM <> 'Stale revision' THEN RAISE; END IF;
  END;
  SELECT "Revision" INTO STRICT rev FROM pas."Profile" WHERE "UID"='test';
  CALL pas."Profile_d"('t4','tester','test',rev);
  BEGIN
    CALL pas."Profile_d"('t4','tester','test',rev);
    RAISE EXCEPTION 'Duplicate delete accepted';
  EXCEPTION WHEN unique_violation THEN NULL;
  END;
  ASSERT NOT EXISTS (SELECT FROM pas."Profile" WHERE "UID"='test');
  ASSERT (SELECT count(*) FROM pas."Profile_A" WHERE "UID"='test')=2;
  ASSERT EXISTS (SELECT FROM pas."Profile_A" WHERE "UID"='test' AND "ChangedBy"='editor');
  ASSERT NOT EXISTS (SELECT FROM pas."Profile_A" a JOIN pas."Event" e USING ("EventID")
    WHERE a."ChangedBy"<>e."Actor" OR a."DateModified"<>e."ProcessedAt");
  ASSERT NOT EXISTS (SELECT FROM pas."Audit" a JOIN pas."Event" e USING ("EventID")
    WHERE a."ChangedBy"<>e."Actor" OR a."DateModified"<>e."ProcessedAt");
  ASSERT NOT EXISTS (SELECT FROM pas."Event" WHERE "RequestID" IN ('missing','stale'));
  ASSERT EXISTS (SELECT FROM pas."Audit" a JOIN pas."Event" e USING ("EventID")
    WHERE e."RequestID"='t4' AND a."Field"='DisplayName'
      AND a."Before"='"Changed"' AND a."After" IS NULL);
END $$;
ROLLBACK;
