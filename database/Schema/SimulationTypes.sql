CREATE TYPE pas.simulation_batch_result AS (
    "BatchId" uuid,
    "ProductVersionId" uuid,
    "CurrentFormulaVersionId" uuid,
    "CurrentRateVersionId" uuid,
    "ProposedFormulaVersionId" uuid,
    "ProposedRateVersionId" uuid,
    "ChangedBy" text,
    "DateModified" timestamptz
);

CREATE TYPE pas.simulation_scenario AS (
    "ScenarioId" uuid,
    "ProposedStartDate" date,
    "FirstAge" integer,
    "FirstSmoker" boolean,
    "SecondAge" integer,
    "SecondSmoker" boolean,
    "TermYears" integer,
    "Frequency" text
);

CREATE TYPE pas.simulation_cover AS (
    "ScenarioId" uuid,
    "BenefitCode" text,
    "CoverBand" text,
    "CoverGbp" numeric
);

CREATE TYPE pas.simulation_result AS (
    "ScenarioId" uuid,
    "IsProposed" boolean,
    "FailureCode" text,
    "PolicyMinimumAdjustmentGbp" numeric,
    "AnnualGbp" numeric,
    "RegularInstalmentGbp" numeric,
    "LastInstalmentGbp" numeric
);

CREATE TYPE pas.simulation_benefit AS (
    "ScenarioId" uuid,
    "IsProposed" boolean,
    "BenefitCode" text,
    "AnnualRate" numeric,
    "BaseGbp" numeric,
    "MedicalLoadingGbp" numeric,
    "OccupationalLoadingGbp" numeric,
    "FeeGbp" numeric,
    "MinimumAdjustmentGbp" numeric,
    "TotalGbp" numeric
);

CREATE TYPE pas.simulation_rate_key AS (
    "FirstAge" integer,
    "FirstSmoker" boolean,
    "SecondAge" integer,
    "SecondSmoker" boolean,
    "TermYears" integer,
    "BenefitCode" text,
    "CoverBand" text
);

CREATE TYPE pas.simulation_rate_result AS (
    "AnnualRate" numeric
);
