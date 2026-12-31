-- Each version is immutable. The service owns form design, field kinds and conditional evaluation.
CREATE TYPE pas.questionnaire_field AS (
    "Code" text,
    "Position" integer,
    "Label" text,
    "Kind" text,
    "Required" boolean,
    "Options" text[],
    "ParentCode" text,
    "VisibleWhenCode" text,
    "VisibleWhenValue" text
);

CREATE TYPE pas.questionnaire_version_result AS (
    "ProductVersionId" uuid,
    "QuestionnaireVersionId" uuid,
    "Fields" pas.questionnaire_field[],
    "ChangedBy" text,
    "DateModified" timestamptz
);

CREATE TABLE pas."QuestionnaireVersion" (
    "QuestionnaireVersionId" uuid PRIMARY KEY,
    "ProductVersionId" uuid NOT NULL REFERENCES pas."ProductVersion",
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL
);
CREATE INDEX "QuestionnairesByProduct" ON pas."QuestionnaireVersion" ("ProductVersionId", "EventID");

CREATE TABLE pas."QuestionnaireField" (
    "QuestionnaireVersionId" uuid NOT NULL REFERENCES pas."QuestionnaireVersion",
    "Code" text NOT NULL CHECK (btrim("Code") <> ''),
    "Position" integer NOT NULL,
    "Label" text NOT NULL,
    "Kind" text NOT NULL,
    "Required" boolean NOT NULL,
    "Options" text[] NOT NULL CHECK (array_position("Options", NULL) IS NULL),
    "ParentCode" text,
    "VisibleWhenCode" text,
    "VisibleWhenValue" text,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuestionnaireVersionId", "Code"),
    UNIQUE ("QuestionnaireVersionId", "Position"),
    FOREIGN KEY ("QuestionnaireVersionId", "ParentCode")
        REFERENCES pas."QuestionnaireField" ("QuestionnaireVersionId", "Code"),
    FOREIGN KEY ("QuestionnaireVersionId", "VisibleWhenCode")
        REFERENCES pas."QuestionnaireField" ("QuestionnaireVersionId", "Code"),
    CHECK (("VisibleWhenCode" IS NULL) = ("VisibleWhenValue" IS NULL))
);

CREATE TYPE pas.underwriting_rule AS (
    "Code" text,
    "Position" integer,
    "FieldCode" text,
    "Operator" text,
    "Operand" text,
    "Outcome" text,
    "Reason" text
);

CREATE TYPE pas.rule_version_result AS (
    "QuestionnaireVersionId" uuid,
    "RuleVersionId" uuid,
    "Rules" pas.underwriting_rule[],
    "ChangedBy" text,
    "DateModified" timestamptz
);

CREATE TABLE pas."RuleVersion" (
    "RuleVersionId" uuid PRIMARY KEY,
    "QuestionnaireVersionId" uuid NOT NULL REFERENCES pas."QuestionnaireVersion",
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    UNIQUE ("RuleVersionId", "QuestionnaireVersionId")
);
CREATE INDEX "RulesByQuestionnaire" ON pas."RuleVersion" ("QuestionnaireVersionId", "EventID");

CREATE TABLE pas."UnderwritingRule" (
    "RuleVersionId" uuid NOT NULL,
    "QuestionnaireVersionId" uuid NOT NULL,
    "Code" text NOT NULL CHECK (btrim("Code") <> ''),
    "Position" integer NOT NULL,
    "FieldCode" text NOT NULL,
    "Operator" text NOT NULL,
    "Operand" text NOT NULL,
    "Outcome" text NOT NULL,
    "Reason" text NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("RuleVersionId", "Code"),
    UNIQUE ("RuleVersionId", "Position"),
    FOREIGN KEY ("RuleVersionId", "QuestionnaireVersionId")
        REFERENCES pas."RuleVersion" ("RuleVersionId", "QuestionnaireVersionId"),
    FOREIGN KEY ("QuestionnaireVersionId", "FieldCode")
        REFERENCES pas."QuestionnaireField" ("QuestionnaireVersionId", "Code")
);
