-- Immutable imports. The version event records the verified author of every row.
CREATE TABLE pas."RateVersion" (
    "RateVersionId" uuid PRIMARY KEY,
    "ProductVersionId" uuid NOT NULL REFERENCES pas."ProductVersion",
    "EffectiveFrom" date NOT NULL,
    "EffectiveTo" date,
    "Status" text NOT NULL CHECK (btrim("Status") <> ''),
    "RowCount" integer NOT NULL CHECK ("RowCount" > 0),
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    CHECK ("EffectiveFrom" < "EffectiveTo")
);

CREATE TABLE pas."Rate" (
    "RateVersionId" uuid NOT NULL REFERENCES pas."RateVersion",
    "FirstAge" integer NOT NULL,
    "FirstSmoker" boolean NOT NULL,
    "SecondAge" integer,
    "SecondSmoker" boolean,
    "TermYears" integer NOT NULL,
    "BenefitCode" text NOT NULL,
    "CoverBand" text NOT NULL,
    "AnnualRate" numeric NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    CHECK (("SecondAge" IS NULL) = ("SecondSmoker" IS NULL)),
    UNIQUE NULLS NOT DISTINCT (
        "RateVersionId", "FirstAge", "FirstSmoker", "SecondAge", "SecondSmoker",
        "TermYears", "BenefitCode", "CoverBand"
    )
);
