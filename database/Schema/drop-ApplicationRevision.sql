DO $$
BEGIN
    LOCK TABLE pas."ApplicationRevision" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."ApplicationRevision") THEN
        RAISE EXCEPTION 'Refusing to discard application revisions or assessments';
    END IF;
END $$;

DROP PROCEDURE pas."ApplicationRevision_u", pas."ApplicationRevision_f";
DROP TABLE pas."ApplicationMatch", pas."ApplicationAnswer", pas."ApplicationLife", pas."ApplicationRevision";
DROP TYPE pas.application_revision, pas.application_life, pas.application_match;
