CALL pas."Profile_u"('seed-staff','demo','insert','pas-staff',NULL,'Sam Taylor',
  ARRAY['Staff'],ARRAY['dashboard.view','internal.view'],NULL);
CALL pas."Profile_u"('seed-broker','demo','insert','pas-broker',NULL,'Alex Morgan',
  ARRAY['Broker'],ARRAY['dashboard.view'],'demo-brokerage-a');
-- Demo only. No authorisation policy is seeded in production.
DO $$
DECLARE
  template text;
BEGIN
  IF EXISTS (SELECT FROM pas."Profile" WHERE "UID" NOT IN ('pas-staff','pas-broker')) OR
     EXISTS (SELECT FROM pas."Event" WHERE "RequestID" NOT IN ('seed-staff','seed-broker'))
  THEN RAISE EXCEPTION 'Demo access setup requires unmodified fixtures'; END IF;

  FOREACH template IN ARRAY ARRAY['Product Administrator','New Business Officer',
    'Underwriter','Senior Underwriter','Policy Administrator','Finance Officer',
    'Claims Assessor','Compliance Officer']
  LOOP
    CALL pas."Role_u"('seed-role-' || template,'demo','insert',template,NULL,'{}');
  END LOOP;
END $$;
CALL pas."Role_u"('seed-role-staff','demo','insert','Staff',NULL,
  ARRAY['dashboard.view','internal.view']);
CALL pas."Role_u"('seed-role-admin','demo','insert','System Administrator',NULL,
  ARRAY['dashboard.view','internal.view','roles.fetch','roles.edit','users.fetch','users.edit']);
CALL pas."Role_u"('seed-role-broker','demo','insert','Broker',NULL,
  ARRAY['customers.edit','customers.fetch','dashboard.view']);
CALL pas."Role_u"('seed-role-broker-admin','demo','insert','Broker Administrator',NULL,
  ARRAY['customers.edit','customers.fetch','dashboard.view']);
CALL pas."Role_u"('seed-role-broker-read','demo','insert','Broker Read-Only',NULL,
  ARRAY['customers.fetch','dashboard.view']);

CALL pas."Profile_u"('seed-admin','demo','insert','pas-admin',NULL,
  'Jamie Quinn',ARRAY['System Administrator'],'{}',NULL);
CALL pas."Profile_u"('seed-broker-b','demo','insert','pas-broker-b',NULL,
  'Robin Ellis',ARRAY['Broker Read-Only'],'{}','demo-brokerage-b');
UPDATE pas."Profile" SET "Username"=substr("UID",5) || '@example.test'
WHERE "UID" IN ('pas-staff','pas-admin','pas-broker','pas-broker-b');
