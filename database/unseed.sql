DO $$
BEGIN
  IF EXISTS (SELECT FROM pas."Event" WHERE "RequestID" NOT IN ('seed-staff','seed-broker')) THEN
    RAISE EXCEPTION 'Refusing demo rollback on a modified database';
  END IF;
  DELETE FROM pas."Audit" WHERE "UID" IN ('pas-staff','pas-broker');
  DELETE FROM pas."Profile" WHERE "UID" IN ('pas-staff','pas-broker');
  DELETE FROM pas."Event" WHERE "RequestID" IN ('seed-staff','seed-broker');
END $$;
