-- No destructive rollback once formulas or synthetic batch history have been retained.
DO $$
BEGIN
    LOCK TABLE pas."FormulaVersion", pas."SimulationBatch" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."FormulaVersion") OR EXISTS (SELECT FROM pas."SimulationBatch") THEN
        RAISE EXCEPTION 'Refusing to remove formula or simulation history';
    END IF;
END $$;

DROP PROCEDURE pas."SimulationBatch_u", pas."SimulationBatch_f", pas."SimulationRate_f";
DROP PROCEDURE pas."FormulaVersion_u", pas."FormulaVersion_f";
DROP TYPE pas.simulation_rate_key, pas.simulation_rate_result, pas.simulation_scenario,
          pas.simulation_cover, pas.simulation_result, pas.simulation_benefit, pas.simulation_batch_result;
DROP TYPE pas.formula_version_result;
DROP TYPE pas.formula_benefit;
DROP TABLE pas."SimulationBenefit", pas."SimulationResult", pas."SimulationCover",
           pas."SimulationScenario", pas."SimulationBatch", pas."FormulaBenefit", pas."FormulaVersion";
