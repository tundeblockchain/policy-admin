-- Each save appends an independent snapshot. Only submitted snapshots have a SubmissionId.
CREATE TABLE pas."ApplicationRevision" (
    "QuoteId" uuid NOT NULL REFERENCES pas."ApplicationDraft",
    "Revision" integer NOT NULL CHECK ("Revision" > 0),
    "SubmissionId" uuid UNIQUE,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Revision")
);

-- Stable codes mirror LifePosition (1 first, 2 second) and AssessmentDisposition (1 recorded, 2 manual).
-- AssessmentOutcome: 1 standard, 2 rated, 3 excluded, 4 evidence, 5 referred, 6 postponed, 7 declined.
CREATE TABLE pas."ApplicationLife" (
    "QuoteId" uuid NOT NULL,
    "Revision" integer NOT NULL,
    "Life" integer NOT NULL CHECK ("Life" IN (1, 2)),
    "Declaration" boolean NOT NULL,
    "Consent" boolean NOT NULL,
    "QuestionnaireVersionId" uuid NOT NULL REFERENCES pas."QuestionnaireVersion",
    "RuleVersionId" uuid,
    "Outcome" integer CHECK ("Outcome" IN (1, 2, 3, 4, 5, 6, 7)),
    "Disposition" integer CHECK ("Disposition" IN (1, 2)),
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Revision", "Life"),
    FOREIGN KEY ("QuoteId", "Revision") REFERENCES pas."ApplicationRevision",
    FOREIGN KEY ("RuleVersionId", "QuestionnaireVersionId")
        REFERENCES pas."RuleVersion" ("RuleVersionId", "QuestionnaireVersionId"),
    CHECK (num_nonnulls("RuleVersionId", "Outcome", "Disposition") IN (0, 3))
);

CREATE TABLE pas."ApplicationAnswer" (
    "QuoteId" uuid NOT NULL,
    "Revision" integer NOT NULL,
    "Life" integer NOT NULL,
    "QuestionnaireVersionId" uuid NOT NULL,
    "FieldCode" text NOT NULL,
    "Occurrence" integer NOT NULL CHECK ("Occurrence" >= 0),
    "Values" text[] NOT NULL CHECK (array_position("Values", NULL) IS NULL),
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Revision", "Life", "FieldCode", "Occurrence"),
    FOREIGN KEY ("QuoteId", "Revision", "Life") REFERENCES pas."ApplicationLife",
    FOREIGN KEY ("QuestionnaireVersionId", "FieldCode") REFERENCES pas."QuestionnaireField"
);

CREATE TABLE pas."ApplicationMatch" (
    "QuoteId" uuid NOT NULL,
    "Revision" integer NOT NULL,
    "Life" integer NOT NULL,
    "RuleVersionId" uuid NOT NULL,
    "Code" text NOT NULL,
    "Position" integer NOT NULL,
    "Outcome" integer NOT NULL CHECK ("Outcome" IN (1, 2, 3, 4, 5, 6, 7)),
    "Reason" text NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Revision", "Life", "Code"),
    FOREIGN KEY ("QuoteId", "Revision", "Life") REFERENCES pas."ApplicationLife",
    FOREIGN KEY ("RuleVersionId", "Code") REFERENCES pas."UnderwritingRule"
);

CREATE TYPE pas.application_match AS (
    "Code" text,
    "Outcome" integer,
    "Reason" text
);

CREATE TYPE pas.application_life AS (
    "Life" integer,
    "Answers" pas.simulation_answer[],
    "Declaration" boolean,
    "Consent" boolean,
    "RuleVersionId" uuid,
    "Outcome" integer,
    "Disposition" integer,
    "Matches" pas.application_match[]
);

CREATE TYPE pas.application_revision AS (
    "Revision" integer,
    "SubmissionId" uuid,
    "Lives" pas.application_life[],
    "ChangedBy" text,
    "DateModified" timestamptz
);
