DO $$
BEGIN
    LOCK TABLE pas."FormulaPublication", pas."FormulaPublication_A" IN ACCESS EXCLUSIVE MODE;
    IF EXISTS (SELECT FROM pas."FormulaPublication") OR EXISTS (SELECT FROM pas."FormulaPublication_A") THEN
        RAISE EXCEPTION 'Refusing to remove formula publication history';
    END IF;
END $$;

DROP PROCEDURE pas."FormulaPublication_f", pas."FormulaEvidence_f", pas."FormulaPublication_u";
DROP TYPE pas.formula_publication_result;
DROP TABLE pas."FormulaPublication_A", pas."FormulaPublication";
