-- Stable codes match QuoteRelation (Root 1, Revision 2, Duplicate 3, Reprice 4)
-- and QuoteStatus (Accepted 2, Converted 3). Never reuse retired numbers.
-- Immutable adjunct to PAS-22. Older quotes retain their original timestamps and have no revision row.
CREATE TABLE pas."QuoteRevision" (
    "QuoteId" uuid PRIMARY KEY REFERENCES pas."Quotation",
    "ParentId" uuid REFERENCES pas."Quotation",
    "Relation" integer NOT NULL CHECK ("Relation" IN (1, 2, 3, 4)),
    "ExpiresAt" timestamptz NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    CHECK ("QuoteId" <> "ParentId")
);

CREATE SEQUENCE pas."ApplicationNumber";

-- Each application handoff identifies exactly one source and cannot be reassigned or duplicated.
CREATE TABLE pas."QuoteAction" (
    "QuoteId" uuid NOT NULL REFERENCES pas."Quotation",
    "Action" integer NOT NULL CHECK ("Action" IN (2, 3)),
    "ApplicationReference" text UNIQUE CHECK (btrim("ApplicationReference") <> ''),
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("QuoteId", "Action")
);

CREATE UNIQUE INDEX "QuoteAction_OneApplication" ON pas."QuoteAction" ("QuoteId")
    WHERE "ApplicationReference" IS NOT NULL;

CREATE TYPE pas.quote_action_result AS (
    "QuoteId" uuid,
    "Action" integer,
    "ApplicationReference" text,
    "DateModified" timestamptz,
    "ChangedBy" text
);

CREATE TYPE pas.stored_quote_result AS (
    "Quote" pas.quote_input,
    "Covers" pas.simulation_cover[],
    "Benefits" pas.simulation_benefit[],
    "PricedAt" timestamptz,
    "ExpiresAt" timestamptz,
    "ParentId" uuid,
    "Relation" integer,
    "Actions" pas.quote_action_result[]
);
