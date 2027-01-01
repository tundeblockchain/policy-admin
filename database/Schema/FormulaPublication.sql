CREATE TYPE pas.formula_publication_result AS (
    "Id" uuid,
    "ProductVersionId" uuid,
    "FormulaVersionId" uuid,
    "EffectiveFrom" date,
    "EffectiveTo" date,
    "Status" text,
    "MakerUid" text,
    "Maker" text,
    "Checker" text,
    "Reason" text,
    "CreatedBy" text,
    "ChangedBy" text,
    "DateModified" timestamptz,
    "Revision" bigint
);

-- A new attempt binds the submitted dates to an immutable version, including existing simulator drafts.
CREATE TABLE pas."FormulaPublication" (
    "Id" uuid PRIMARY KEY,
    "FormulaVersionId" uuid NOT NULL REFERENCES pas."FormulaVersion",
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    "Status" text NOT NULL CHECK (btrim("Status") <> ''),
    "MakerUid" text NOT NULL,
    "Maker" text NOT NULL,
    "CheckerUid" text,
    "Checker" text,
    "Reason" text,
    "SubmittedEventID" bigint NOT NULL REFERENCES pas."Event",
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    CHECK ("EffectiveFrom" < "EffectiveTo"),
    CHECK (("CheckerUid" IS NULL) = ("Checker" IS NULL))
);

CREATE INDEX "FormulaPublicationAttempts" ON pas."FormulaPublication" ("FormulaVersionId", "SubmittedEventID" DESC);

CREATE TABLE pas."FormulaPublication_A" (
    LIKE pas."FormulaPublication" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Id", "EventID"),
    FOREIGN KEY ("SubmittedEventID") REFERENCES pas."Event",
    FOREIGN KEY ("EventID") REFERENCES pas."Event"
);
