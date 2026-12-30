DO $$
BEGIN
  LOCK TABLE pas."Event" IN SHARE ROW EXCLUSIVE MODE;
  IF (SELECT count(*) FROM pas."Event") <> 17 OR
     EXISTS (SELECT FROM pas."Event" WHERE "Actor"<>'demo') THEN
    RAISE EXCEPTION 'Refusing demo rollback with changed event history';
  END IF;
  DELETE FROM pas."Audit" a USING pas."Event" e
    WHERE a."EventID"=e."EventID" AND e."RequestID" NOT IN ('seed-staff','seed-broker');
  DELETE FROM pas."Profile" WHERE "UID" IN ('pas-admin','pas-broker-b');
  UPDATE pas."Profile" SET "Username"=NULL WHERE "UID" IN ('pas-staff','pas-broker');
  DELETE FROM pas."Role";
  DELETE FROM pas."Event" WHERE "RequestID" NOT IN ('seed-staff','seed-broker');
END $$;
DO $$
BEGIN
  IF EXISTS (SELECT FROM pas."Event" WHERE "RequestID" NOT IN ('seed-staff','seed-broker')) THEN
    RAISE EXCEPTION 'Refusing demo rollback on a modified database';
  END IF;
  DELETE FROM pas."Audit" WHERE "UID" IN ('pas-staff','pas-broker');
  DELETE FROM pas."Profile" WHERE "UID" IN ('pas-staff','pas-broker');
  DELETE FROM pas."Event" WHERE "RequestID" IN ('seed-staff','seed-broker');
END $$;
