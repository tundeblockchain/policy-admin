-- Immutable actions. Kind: 1 claim, 2 request, 3 receipt, 4 decision, 5 offer, 6 acceptance,
-- 7 carryover review, 8 override approval, 9 reminder, 10 pending decision,
-- 11 reassignment, 12 evidence attachment, 13 renewal.
-- Life and Outcome follow ApplicationLife.
-- Category: 1 medical report, 2 examination, 3 financial, 4 identity, 5 occupation, 6 declaration.
CREATE TABLE pas."UnderwritingAction" (
    "QuoteId" uuid NOT NULL,
    "Revision" integer NOT NULL CHECK ("Revision" > 0),
    "SubmissionId" uuid NOT NULL REFERENCES pas."ApplicationRevision" ("SubmissionId"),
    "ApplicationRevision" integer NOT NULL,
    "Kind" integer NOT NULL CHECK ("Kind" IN (1,2,3,4,5,6,7,8,9,10,11,12,13)),
    "Life" integer CHECK ("Life" IN (1,2)),
    "RelatedRevision" integer CHECK ("RelatedRevision" < "Revision"),
    "Category" integer CHECK ("Category" IN (1,2,3,4,5,6)),
    "DueDate" date,
    "Outcome" integer CHECK ("Outcome" IN (1,2,3,4,5,6,7)),
    "Reason" text,
    -- Require exact pennies within .NET decimal capacity. Never round a persisted premium.
    "AnnualGbp" numeric CHECK ("AnnualGbp" = trunc("AnnualGbp", 2) AND abs("AnnualGbp") < 1e26),
    "ExpiresAt" timestamptz,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ActorUid" text NOT NULL CHECK ("ActorUid" ~ '[^[:space:]]'),
    "AssigneeUid" text CHECK ("AssigneeUid" ~ '[^[:space:]]'),
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Revision"),
    CHECK (("Kind" = 11) = ("AssigneeUid" IS NOT NULL)),
    CHECK ("Kind" <> 12 OR ("RelatedRevision" IS NOT NULL AND "Life" IS NOT NULL)),
    FOREIGN KEY ("QuoteId", "ApplicationRevision") REFERENCES pas."ApplicationRevision",
    FOREIGN KEY ("QuoteId", "ApplicationRevision", "Life") REFERENCES pas."ApplicationLife",
    FOREIGN KEY ("QuoteId", "RelatedRevision") REFERENCES pas."UnderwritingAction"
);

-- Benefit: 1 life, 2 accelerated critical illness, 3 additional critical illness.
-- Kind: 1 percentage, 2 fixed amount, 3 per thousand. Position preserves input order.
CREATE TABLE pas."UnderwritingLoading" (
    "QuoteId" uuid NOT NULL,
    "Revision" integer NOT NULL,
    "Position" integer NOT NULL CHECK ("Position" > 0),
    "Life" integer NOT NULL CHECK ("Life" IN (1,2)),
    "Benefit" integer NOT NULL CHECK ("Benefit" IN (1,2,3)),
    "Kind" integer NOT NULL CHECK ("Kind" IN (1,2,3)),
    -- Reject precision loss instead of coercing excess decimal places to numeric(18,6).
    "Amount" numeric NOT NULL CHECK ("Amount" = trunc("Amount", 6) AND abs("Amount") < 1e12),
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Revision", "Position"),
    FOREIGN KEY ("QuoteId", "Revision") REFERENCES pas."UnderwritingAction"
);

-- Benefit codes match UnderwritingLoading. Kind: 1 exclusion, 2 benefit removal.
CREATE TABLE pas."UnderwritingTerm" (
    "QuoteId" uuid NOT NULL,
    "Revision" integer NOT NULL,
    "Position" integer NOT NULL CHECK ("Position" > 0),
    "Life" integer NOT NULL CHECK ("Life" IN (1,2)),
    "Benefit" integer NOT NULL CHECK ("Benefit" IN (1,2,3)),
    "Kind" integer NOT NULL CHECK ("Kind" IN (1,2)),
    "Reason" text NOT NULL CHECK ("Reason" ~ '[^[:space:]]'),
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Revision", "Position"),
    FOREIGN KEY ("QuoteId", "Revision") REFERENCES pas."UnderwritingAction"
);

-- One immutable binary per attachment action. Storage ceiling is 5 MiB.
CREATE TABLE pas."EvidenceContent" (
    "QuoteId" uuid NOT NULL,
    "Revision" integer NOT NULL,
    "FileName" text NOT NULL CHECK ("FileName" ~ '[^[:space:]]'),
    "MediaType" text NOT NULL CHECK ("MediaType" ~ '[^[:space:]]'),
    "Content" bytea NOT NULL CHECK (octet_length("Content") BETWEEN 1 AND 5 * 1024 * 1024),
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Revision"),
    FOREIGN KEY ("QuoteId", "Revision") REFERENCES pas."UnderwritingAction"
);

CREATE TYPE pas.underwriting_term AS (
    "Life" integer,
    "Benefit" integer,
    "Kind" integer,
    "Reason" text
);

CREATE TYPE pas.underwriting_loading AS (
    "Life" integer,
    "Benefit" integer,
    "Kind" integer,
    "Amount" numeric
);

CREATE TYPE pas.underwriting_action AS (
    "Revision" integer,
    "SubmissionId" uuid,
    "Kind" integer,
    "Life" integer,
    "RelatedRevision" integer,
    "Category" integer,
    "DueDate" date,
    "Outcome" integer,
    "Reason" text,
    "AnnualGbp" numeric,
    "ExpiresAt" timestamptz,
    "ChangedBy" text,
    "DateModified" timestamptz,
    "Loadings" pas.underwriting_loading[],
    "ActorUid" text,
    "AssigneeUid" text,
    "Terms" pas.underwriting_term[],
    "FileName" text,
    "MediaType" text,
    "Content" bytea
);
