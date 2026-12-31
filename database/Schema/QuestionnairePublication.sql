CREATE TYPE pas.questionnaire_publication_result AS (
    "Id" uuid,
    "QuestionnaireVersionId" uuid,
    "RuleVersionId" uuid,
    "Status" text,
    "MakerUid" text,
    "Maker" text,
    "Checker" text,
    "Revision" bigint,
    "Reason" text,
    "ChangedBy" text,
    "DateModified" timestamptz
);

-- An attempt refers to an immutable pair. Resubmission creates a separate request.
CREATE TABLE pas."QuestionnairePublication" (
    "Id" uuid PRIMARY KEY,
    "QuestionnaireVersionId" uuid NOT NULL,
    "RuleVersionId" uuid NOT NULL,
    "Status" text NOT NULL CHECK (btrim("Status") <> ''),
    "MakerUid" text NOT NULL,
    "Maker" text NOT NULL,
    "CheckerUid" text,
    "Checker" text,
    "Reason" text,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    FOREIGN KEY ("RuleVersionId", "QuestionnaireVersionId")
        REFERENCES pas."RuleVersion" ("RuleVersionId", "QuestionnaireVersionId"),
    CHECK (("CheckerUid" IS NULL) = ("Checker" IS NULL))
);

CREATE TABLE pas."QuestionnairePublication_A" (
    LIKE pas."QuestionnairePublication" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Id", "EventID"),
    FOREIGN KEY ("EventID") REFERENCES pas."Event"
);
