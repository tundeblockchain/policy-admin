-- Removing a questionnaire version would also remove every linked rule and simulation.
DO $$
BEGIN
    LOCK TABLE pas."QuestionnaireVersion" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."QuestionnaireVersion") THEN
        RAISE EXCEPTION 'Refusing to remove questionnaire history';
    END IF;
END $$;

DROP PROCEDURE pas."RuleSimulation_u", pas."RuleSimulation_f";
DROP PROCEDURE pas."RuleVersion_u", pas."RuleVersion_f";
DROP PROCEDURE pas."QuestionnaireVersion_u", pas."QuestionnaireVersion_f";
DROP TYPE pas.rule_simulation_result, pas.rule_version_result, pas.questionnaire_version_result;
DROP TYPE pas.simulation_answer, pas.underwriting_rule, pas.questionnaire_field;
DROP TABLE pas."SimulationMatch", pas."SimulationAnswer", pas."RuleSimulation";
DROP TABLE pas."UnderwritingRule", pas."RuleVersion", pas."QuestionnaireField", pas."QuestionnaireVersion";
