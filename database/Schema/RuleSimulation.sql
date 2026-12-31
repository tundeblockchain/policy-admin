-- Only synthetic scenarios. Attachment answers are references, never file contents.
CREATE TYPE pas.simulation_answer AS (
    "FieldCode" text,
    "Occurrence" integer,
    "Values" text[]
);

CREATE TYPE pas.rule_simulation_result AS (
    "SimulationId" uuid,
    "ProductVersionId" uuid,
    "QuestionnaireVersionId" uuid,
    "RuleVersionId" uuid,
    "Scenario" text,
    "Outcome" text,
    "MatchedRuleCodes" text[],
    "Answers" pas.simulation_answer[],
    "ChangedBy" text,
    "DateModified" timestamptz
);

CREATE TABLE pas."RuleSimulation" (
    "SimulationId" uuid PRIMARY KEY,
    "RuleVersionId" uuid NOT NULL,
    "QuestionnaireVersionId" uuid NOT NULL,
    "Scenario" text NOT NULL,
    "Outcome" text NOT NULL,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    UNIQUE ("SimulationId", "RuleVersionId"),
    UNIQUE ("SimulationId", "QuestionnaireVersionId"),
    FOREIGN KEY ("RuleVersionId", "QuestionnaireVersionId")
        REFERENCES pas."RuleVersion" ("RuleVersionId", "QuestionnaireVersionId")
);
CREATE INDEX "SimulationsByRuleVersion" ON pas."RuleSimulation" ("RuleVersionId", "EventID");

CREATE TABLE pas."SimulationAnswer" (
    "SimulationId" uuid NOT NULL,
    "QuestionnaireVersionId" uuid NOT NULL,
    "FieldCode" text NOT NULL,
    "Occurrence" integer NOT NULL,
    "Values" text[] NOT NULL CHECK (array_position("Values", NULL) IS NULL),
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("SimulationId", "FieldCode", "Occurrence"),
    FOREIGN KEY ("SimulationId", "QuestionnaireVersionId")
        REFERENCES pas."RuleSimulation" ("SimulationId", "QuestionnaireVersionId"),
    FOREIGN KEY ("QuestionnaireVersionId", "FieldCode")
        REFERENCES pas."QuestionnaireField" ("QuestionnaireVersionId", "Code")
);

CREATE TABLE pas."SimulationMatch" (
    "SimulationId" uuid NOT NULL,
    "RuleVersionId" uuid NOT NULL,
    "RuleCode" text NOT NULL,
    "Position" bigint NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("SimulationId", "RuleCode"),
    UNIQUE ("SimulationId", "Position"),
    FOREIGN KEY ("SimulationId", "RuleVersionId")
        REFERENCES pas."RuleSimulation" ("SimulationId", "RuleVersionId"),
    FOREIGN KEY ("RuleVersionId", "RuleCode")
        REFERENCES pas."UnderwritingRule" ("RuleVersionId", "Code")
);
