-- Immutable policy-level settings and per-benefit factors.
CREATE TABLE pas."FormulaVersion" (
    "FormulaVersionId" uuid PRIMARY KEY,
    "ProductVersionId" uuid NOT NULL REFERENCES pas."ProductVersion",
    "PolicyFeeGbp" numeric NOT NULL,
    "MinimumAnnualGbp" numeric NOT NULL,
    "Rounding" text NOT NULL,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL
);

CREATE TABLE pas."FormulaBenefit" (
    "FormulaVersionId" uuid NOT NULL REFERENCES pas."FormulaVersion",
    "BenefitCode" text NOT NULL,
    "RateMultiplier" numeric NOT NULL,
    "MedicalLoadingPercent" numeric NOT NULL,
    "OccupationalLoadingPercent" numeric NOT NULL,
    "AnnualFeeGbp" numeric NOT NULL,
    "MinimumAnnualGbp" numeric NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("FormulaVersionId", "BenefitCode")
);

CREATE TYPE pas.formula_benefit AS (
    "BenefitCode" text,
    "RateMultiplier" numeric,
    "MedicalLoadingPercent" numeric,
    "OccupationalLoadingPercent" numeric,
    "AnnualFeeGbp" numeric,
    "MinimumAnnualGbp" numeric
);

CREATE TYPE pas.formula_version_result AS (
    "FormulaVersionId" uuid,
    "ProductVersionId" uuid,
    "PolicyFeeGbp" numeric,
    "MinimumAnnualGbp" numeric,
    "Rounding" text,
    "Benefits" pas.formula_benefit[],
    "ChangedBy" text,
    "DateModified" timestamptz
);
