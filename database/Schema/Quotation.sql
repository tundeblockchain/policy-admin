-- Immutable settings written in the same transaction as the product draft.
CREATE TABLE pas."CoverBand" (
    "ProductVersionId" uuid PRIMARY KEY REFERENCES pas."ProductVersion",
    "UpperLimits" numeric[] NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL
);

CREATE TYPE pas.cover_band_result AS (
    "ProductVersionId" uuid,
    "UpperLimits" numeric[]
);

CREATE SEQUENCE pas."QuotationNumber" AS bigint;
CREATE TYPE pas.quote_input AS (
    "QuoteId" uuid,
    "Reference" text,
    "ProductVersionId" uuid,
    "RateVersionId" uuid,
    "FormulaVersionId" uuid,
    "BrokerageId" text,
    "AssignedSubject" text,
    "FirstCustomerReference" text,
    "SecondCustomerReference" text,
    "ProposedStartDate" date,
    "FirstBirthDate" date,
    "FirstSmoker" boolean,
    "SecondBirthDate" date,
    "SecondSmoker" boolean,
    "TermYears" integer,
    "Frequency" text,
    "PolicyMinimumAdjustmentGbp" numeric,
    "AnnualGbp" numeric,
    "RegularInstalmentGbp" numeric,
    "LastInstalmentGbp" numeric,
    "ChangedBy" text
);

-- Keep the original customer references as snapshots even after a customer merge.
CREATE TABLE pas."Quotation" (
    "QuoteId" uuid NOT NULL PRIMARY KEY,
    "Reference" text NOT NULL UNIQUE,
    "ProductVersionId" uuid NOT NULL REFERENCES pas."ProductVersion",
    "RateVersionId" uuid NOT NULL REFERENCES pas."RateVersion",
    "FormulaVersionId" uuid NOT NULL REFERENCES pas."FormulaVersion",
    "BrokerageId" text,
    "AssignedSubject" text NOT NULL,
    "FirstCustomerReference" text,
    "SecondCustomerReference" text,
    "ProposedStartDate" date NOT NULL,
    "FirstBirthDate" date NOT NULL,
    "FirstSmoker" boolean NOT NULL,
    "SecondBirthDate" date,
    "SecondSmoker" boolean,
    "TermYears" integer NOT NULL,
    "Frequency" text NOT NULL,
    "PolicyMinimumAdjustmentGbp" numeric NOT NULL,
    "AnnualGbp" numeric NOT NULL,
    "RegularInstalmentGbp" numeric NOT NULL,
    "LastInstalmentGbp" numeric NOT NULL,
    "ChangedBy" text NOT NULL,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "DateModified" timestamptz NOT NULL,
    CHECK (("SecondBirthDate" IS NULL) = ("SecondSmoker" IS NULL))
);

CREATE TABLE pas."QuotationBenefit" (
    "QuoteId" uuid NOT NULL REFERENCES pas."Quotation",
    "BenefitCode" text NOT NULL,
    "CoverBand" text NOT NULL,
    "CoverGbp" numeric NOT NULL,
    "AnnualRate" numeric NOT NULL,
    "BaseGbp" numeric NOT NULL,
    "MedicalLoadingGbp" numeric NOT NULL,
    "OccupationalLoadingGbp" numeric NOT NULL,
    "FeeGbp" numeric NOT NULL,
    "MinimumAdjustmentGbp" numeric NOT NULL,
    "TotalGbp" numeric NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "BenefitCode")
);
