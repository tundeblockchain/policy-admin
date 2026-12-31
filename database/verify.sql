\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
DO $$ BEGIN
  ASSERT NOT EXISTS (
    SELECT FROM pg_proc p, unnest(p.proallargtypes) t
    WHERE p.pronamespace='pas'::regnamespace AND p.prokind='p'
      AND t NOT IN ('uuid'::regtype,'numeric'::regtype,'text'::regtype,'text[]'::regtype,'bigint'::regtype,'boolean'::regtype,'date'::regtype,'refcursor'::regtype,
          'pas.product_version_result'::regtype, 'pas.product_version_result[]'::regtype,
          'pas.publication_result[]'::regtype, 'pas.publication_rate_result[]'::regtype, 'integer'::regtype,
          'pas.manageduser_result[]'::regtype, 'pas.managedrole_result[]'::regtype, 'pas.approvalrow_result[]'::regtype,
          'pas.authoritylimit_result[]'::regtype, 'pas.customersummary_result[]'::regtype, 'pas.customerrow_result[]'::regtype,
          'pas.addressrow_result[]'::regtype, 'pas.customerrelationship_result[]'::regtype, 'pas.matchcandidate_result[]'::regtype,
          'pas.mergerow_result[]'::regtype, 'pas.mergecustomer_result[]'::regtype, 'pas.personalrelationship_result[]'::regtype)
      AND t NOT IN ('uuid[]'::regtype, 'numeric[]'::regtype, 'boolean[]'::regtype, 'date[]'::regtype, 'integer[]'::regtype, 'bigint[]'::regtype)
  );
  ASSERT NOT EXISTS (SELECT FROM information_schema.columns WHERE table_schema='pas'
    GROUP BY table_name HAVING NOT (
      array_agg(column_name::text) FILTER (WHERE is_nullable='NO') @> ARRAY['ChangedBy','DateModified']
    ) IS TRUE);
  ASSERT EXISTS (SELECT FROM pas."Profile" p JOIN pas."Event" e USING ("EventID")
    WHERE p."UID"='pas-staff' AND p."ChangedBy"='demo' AND p."DateModified"=e."ProcessedAt");
  BEGIN CALL pas."Profile_u"('blank','  ','insert','blank',NULL,'Invalid','{}','{}',NULL);
    RAISE EXCEPTION 'Blank username accepted';
  EXCEPTION WHEN check_violation THEN NULL; END;
END $$;
CALL pas."Profile_u"('disabled','tester','insert','inactive',NULL,'Disabled','{}','{}',NULL,false);
CALL pas."Profile_u"('empty','tester','insert','empty',NULL,'Empty','{}','{}',NULL);
SET LOCAL ROLE pas_api;
DO $$ DECLARE
  display_name text; assigned text[]; grants text[]; brokerage text;
  users refcursor; roles refcursor; item record;
  staff_revision bigint; role_revision bigint;
  admin_seen boolean := false; broker_seen boolean := false;
BEGIN
  CALL pas."Profile_f"('pas-staff',display_name,assigned,grants,brokerage);
  ASSERT display_name='Sam Taylor' AND assigned=ARRAY['Staff'] AND brokerage IS NULL;
  ASSERT grants=ARRAY['approvals.approve','approvals.fetch','customers.edit','customers.fetch','dashboard.view','internal.view'];
  CALL pas."Profile_f"('pas-broker',display_name,assigned,grants,brokerage);
  ASSERT display_name='Alex Morgan' AND assigned=ARRAY['Broker'] AND brokerage='demo-brokerage-a';
  ASSERT grants=ARRAY['customers.edit','customers.fetch','dashboard.view'];
  CALL pas."Profile_f"('pas-broker-b',display_name,assigned,grants,brokerage);
  ASSERT grants=ARRAY['customers.fetch','dashboard.view'] AND brokerage='demo-brokerage-b';
  CALL pas."Profile_f"('pas-unmapped',display_name,assigned,grants,brokerage);
  ASSERT display_name IS NULL AND grants IS NULL;
  CALL pas."Profile_f"('inactive',display_name,assigned,grants,brokerage);
  ASSERT display_name IS NULL AND grants IS NULL;
  CALL pas."Profile_f"('empty',display_name,assigned,grants,brokerage);
  ASSERT grants='{}' AND assigned='{}';
  BEGIN DELETE FROM pas."Profile" WHERE false;
    RAISE EXCEPTION 'Unexpected direct access';
  EXCEPTION WHEN insufficient_privilege THEN NULL; END;
  BEGIN CALL pas."Profile_d"('denied','tester','pas-broker',NULL);
    RAISE EXCEPTION 'Unexpected permission to call a write routine';
  EXCEPTION WHEN insufficient_privilege THEN NULL; END;
  CALL pas."Role_u"('create-role','admin@example.test','insert','Reader',NULL,
    ARRAY['dashboard.view','records.fetch']);
  CALL pas."Access_f"(users,roles);
  ASSERT users::text='access_users' AND roles::text='access_roles';
  LOOP
    FETCH users INTO item;
    EXIT WHEN NOT FOUND;
    IF item."Uid"='pas-admin' THEN admin_seen := item."Username"='admin@example.test'; END IF;
    IF item."Uid"='pas-broker-b' THEN broker_seen := item."Roles"=ARRAY['Broker Read-Only']; END IF;
    IF item."Uid"='pas-staff' THEN staff_revision := item."Revision"; END IF;
  END LOOP;
  CLOSE users;
  ASSERT admin_seen AND broker_seen;
  LOOP
    FETCH roles INTO item;
    EXIT WHEN NOT FOUND;
    IF item."Name"='Reader' THEN role_revision := item."Revision"; END IF;
  END LOOP;
  CLOSE roles;
  CALL pas."UserRoles_u"('assign-role','admin@example.test','pas-staff',staff_revision,ARRAY['Staff','Reader'],true);
  CALL pas."Profile_f"('pas-staff',display_name,assigned,grants,brokerage);
  ASSERT grants=ARRAY['approvals.approve','approvals.fetch','customers.edit','customers.fetch','dashboard.view','internal.view','records.fetch'];
  CALL pas."Role_u"('revoke','admin@example.test','update','Reader',role_revision,'{}');
  CALL pas."Profile_f"('pas-staff',display_name,assigned,grants,brokerage);
  ASSERT grants=ARRAY['approvals.approve','approvals.fetch','customers.edit','customers.fetch','dashboard.view','internal.view'];
  BEGIN CALL pas."Role_u"('stale-role','admin@example.test','update','Reader',role_revision,'{}');
    RAISE EXCEPTION 'Stale role update succeeded';
  EXCEPTION WHEN raise_exception THEN
    IF SQLERRM <> 'Stale revision' THEN RAISE; END IF;
  END;
  BEGIN CALL pas."UserRoles_u"('bad-role','admin@example.test','pas-staff',staff_revision,ARRAY['Missing'],true);
    RAISE EXCEPTION 'Missing role accepted';
  EXCEPTION WHEN foreign_key_violation THEN NULL; END;
END $$;
RESET ROLE;
DO $do$ DECLARE rev bigint; n text; r text[]; p text[]; b text; BEGIN
  CALL pas."Role_f"('Reader',n,p,rev);
  ASSERT n='Reader' AND p='{}' AND rev IS NOT NULL;
  SELECT "Revision" INTO STRICT rev FROM pas."Profile" WHERE "UID"='pas-staff';
  CALL pas."UserRoles_u"('remove-all','admin@example.test','pas-staff',rev,'{}',true);
  CALL pas."Profile_f"('pas-staff',n,r,p,b);
  ASSERT p='{}' AND r='{}';
  ASSERT EXISTS (SELECT FROM pas."Role_A" a JOIN pas."Event" e ON a."ReplacedBy"=e."EventID"
    WHERE e."RequestID"='revoke' AND a."Name"='Reader' AND a."ChangedBy"='admin@example.test');
  ASSERT EXISTS (SELECT FROM pas."Audit" a JOIN pas."Event" e USING ("EventID")
    WHERE e."RequestID"='revoke' AND a."Field"='Permissions' AND a."After"='{}');
  ASSERT EXISTS (SELECT FROM pas."Profile_A" WHERE "UID"='pas-staff' AND "Username"='staff@example.test');
  ASSERT NOT EXISTS (SELECT FROM pas."Event" WHERE "RequestID" IN ('bad-role','stale-role'));
END $do$;
DO $profile$ DECLARE rev bigint; BEGIN
  CALL pas."Profile_u"('t1','tester','insert','test',NULL,'Initial','{}','{}',NULL);
  ASSERT NOT EXISTS (SELECT FROM pas."Profile_A" WHERE "UID"='test');
  SELECT "Revision" INTO STRICT rev FROM pas."Profile" WHERE "UID"='test';
  BEGIN CALL pas."Profile_u"('t2','tester','update','test',rev,NULL,'{}','{}',NULL);
    RAISE EXCEPTION 'Invalid name accepted';
  EXCEPTION WHEN not_null_violation THEN NULL; END;
  ASSERT NOT EXISTS (SELECT FROM pas."Profile_A" WHERE "UID"='test');
  ASSERT NOT EXISTS (SELECT FROM pas."Event" WHERE "RequestID"='t2');
  ASSERT EXISTS (SELECT FROM pas."Profile" WHERE "Revision"=rev AND "DisplayName"='Initial');
  ASSERT NOT EXISTS (SELECT FROM pas."Audit" WHERE "UID"='test' AND "EventID"<>rev);
  BEGIN CALL pas."Profile_u"('missing','tester','update','absent',rev,'Changed','{}','{}',NULL);
    RAISE EXCEPTION 'Missing profile became an insert';
  EXCEPTION WHEN no_data_found THEN NULL; END;
  CALL pas."Profile_u"('t3','editor','update','test',rev,'Changed','{}','{}',NULL);
  ASSERT EXISTS (SELECT FROM pas."Profile" p JOIN pas."Event" e USING ("EventID")
    WHERE p."UID"='test' AND p."ChangedBy"='editor' AND p."DateModified"=e."DateModified");
  ASSERT EXISTS (SELECT FROM pas."Audit" a JOIN pas."Event" e USING ("EventID")
    WHERE e."RequestID"='t3' AND a."Field"='DisplayName'
      AND a."Before"='Initial' AND a."After"='Changed');
  ASSERT EXISTS (SELECT FROM pas."Profile_A" a JOIN pas."Event" e ON e."EventID"=a."ReplacedBy"
    WHERE a."UID"='test' AND a."EventID"=rev AND e."RequestID"='t3' AND a."DisplayName"='Initial');
  BEGIN CALL pas."Profile_d"('stale','tester','test',rev);
    RAISE EXCEPTION 'Stale write succeeded';
  EXCEPTION WHEN raise_exception THEN
    IF SQLERRM <> 'Stale revision' THEN RAISE; END IF;
  END;
  SELECT "Revision" INTO STRICT rev FROM pas."Profile" WHERE "UID"='test';
  CALL pas."Profile_d"('t4','tester','test',rev);
  BEGIN CALL pas."Profile_d"('t4','tester','test',rev);
    RAISE EXCEPTION 'Duplicate delete accepted';
  EXCEPTION WHEN unique_violation THEN NULL; END;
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
      AND a."Before"='Changed' AND a."After" IS NULL);
END $profile$;
ROLLBACK;
