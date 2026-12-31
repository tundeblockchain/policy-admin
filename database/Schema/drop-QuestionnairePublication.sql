-- Roll back only unused infrastructure. Keep decisions and evidence together after the first write.
DO $$
BEGIN
    LOCK TABLE pas."QuestionnairePublication", pas."QuestionnairePublication_A" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."QuestionnairePublication")
        OR EXISTS (SELECT FROM pas."QuestionnairePublication_A") THEN
        RAISE EXCEPTION 'Refusing to remove questionnaire publication history';
    END IF;
END $$;

DROP PROCEDURE pas."QuestionnairePublication_f", pas."QuestionnairePublication_u";
DROP TYPE pas.questionnaire_publication_result;
DROP TABLE pas."QuestionnairePublication_A", pas."QuestionnairePublication";
