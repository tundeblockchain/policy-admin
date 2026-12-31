-- One batch compares two immutable configurations for the same product version.
CREATE TABLE pas."SimulationBatch" (
    "BatchId" uuid PRIMARY KEY,
    "ProductVersionId" uuid NOT NULL REFERENCES pas."ProductVersion",
    "CurrentFormulaVersionId" uuid NOT NULL REFERENCES pas."FormulaVersion",
    "CurrentRateVersionId" uuid NOT NULL REFERENCES pas."RateVersion",
    "ProposedFormulaVersionId" uuid NOT NULL REFERENCES pas."FormulaVersion",
    "ProposedRateVersionId" uuid NOT NULL REFERENCES pas."RateVersion",
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL
);

CREATE TABLE pas."SimulationScenario" (
    "BatchId" uuid NOT NULL REFERENCES pas."SimulationBatch",
    "ScenarioId" uuid NOT NULL,
    "ProposedStartDate" date NOT NULL,
    "FirstAge" integer NOT NULL,
    "FirstSmoker" boolean NOT NULL,
    "SecondAge" integer,
    "SecondSmoker" boolean,
    "TermYears" integer NOT NULL,
    "Frequency" text NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("BatchId", "ScenarioId"),
    CHECK (("SecondAge" IS NULL) = ("SecondSmoker" IS NULL))
);

CREATE TABLE pas."SimulationCover" (
    "BatchId" uuid NOT NULL,
    "ScenarioId" uuid NOT NULL,
    "BenefitCode" text NOT NULL,
    "CoverBand" text NOT NULL,
    "CoverGbp" numeric NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("BatchId", "ScenarioId", "BenefitCode"),
    FOREIGN KEY ("BatchId", "ScenarioId") REFERENCES pas."SimulationScenario"
);

CREATE TABLE pas."SimulationResult" (
    "BatchId" uuid NOT NULL,
    "ScenarioId" uuid NOT NULL,
    "IsProposed" boolean NOT NULL,
    "FailureCode" text,
    "PolicyMinimumAdjustmentGbp" numeric,
    "AnnualGbp" numeric,
    "RegularInstalmentGbp" numeric,
    "LastInstalmentGbp" numeric,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("BatchId", "ScenarioId", "IsProposed"),
    FOREIGN KEY ("BatchId", "ScenarioId") REFERENCES pas."SimulationScenario",
    CHECK (("FailureCode" IS NULL AND
            num_nulls("PolicyMinimumAdjustmentGbp", "AnnualGbp", "RegularInstalmentGbp", "LastInstalmentGbp") = 0)
        OR ("FailureCode" IS NOT NULL AND
            num_nonnulls("PolicyMinimumAdjustmentGbp", "AnnualGbp", "RegularInstalmentGbp", "LastInstalmentGbp") = 0))
);

CREATE TABLE pas."SimulationBenefit" (
    "BatchId" uuid NOT NULL,
    "ScenarioId" uuid NOT NULL,
    "IsProposed" boolean NOT NULL,
    "BenefitCode" text NOT NULL,
    "AnnualRate" numeric NOT NULL,
    "BaseGbp" numeric NOT NULL,
    "MedicalLoadingGbp" numeric NOT NULL,
    "OccupationalLoadingGbp" numeric NOT NULL,
    "FeeGbp" numeric NOT NULL,
    "MinimumAdjustmentGbp" numeric NOT NULL,
    "TotalGbp" numeric NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("BatchId", "ScenarioId", "IsProposed", "BenefitCode"),
    FOREIGN KEY ("BatchId", "ScenarioId", "IsProposed") REFERENCES pas."SimulationResult",
    FOREIGN KEY ("BatchId", "ScenarioId", "BenefitCode") REFERENCES pas."SimulationCover"
);
