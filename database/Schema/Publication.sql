CREATE TYPE pas.publication_rate_result AS (
    "FirstAge" integer,
    "FirstSmoker" boolean,
    "SecondAge" integer,
    "SecondSmoker" boolean,
    "TermYears" integer,
    "BenefitCode" text,
    "CoverBand" text,
    "AnnualRate" numeric,
    "PreviousRate" numeric
);

-- Approval attempts refer to immutable draft snapshots. Revision is the event that last changed the attempt.
CREATE TYPE pas.publication_result AS (
    "Id" uuid,
    "ProductVersionId" uuid,
    "RateVersionId" uuid,
    "Status" text,
    "MakerUid" text,
    "Maker" text,
    "Checker" text,
    "Revision" bigint,
    "Reason" text,
    "ChangedBy" text,
    "DateModified" timestamptz,
    "CreatedBy" text
);

CREATE TABLE pas."Publication" (
    "Id" uuid PRIMARY KEY,
    "ProductVersionId" uuid NOT NULL REFERENCES pas."ProductVersion",
    "RateVersionId" uuid REFERENCES pas."RateVersion",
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

CREATE TABLE pas."Publication_A" (
    LIKE pas."Publication" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Id", "EventID"),
    FOREIGN KEY ("SubmittedEventID") REFERENCES pas."Event",
    FOREIGN KEY ("EventID") REFERENCES pas."Event"
);

-- Select the most recent submission separately for each draft, independently of decision time.
CREATE INDEX "PublicationProduct" ON pas."Publication" ("ProductVersionId", "SubmittedEventID" DESC)
    WHERE "RateVersionId" IS NULL;
CREATE INDEX "PublicationRate" ON pas."Publication" ("RateVersionId", "SubmittedEventID" DESC)
    WHERE "RateVersionId" IS NOT NULL;
