-- Immutable adjunct to PAS-22. Older quotes retain their original timestamps and have no revision row.
CREATE TABLE pas."QuoteRevision" (
    "QuoteId" uuid PRIMARY KEY REFERENCES pas."Quotation",
    "ParentId" uuid REFERENCES pas."Quotation",
    "Relation" text NOT NULL CHECK (btrim("Relation") <> ''),
    "ExpiresAt" timestamptz NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    CHECK ("QuoteId" <> "ParentId")
);

CREATE SEQUENCE pas."ApplicationNumber";

-- Each application handoff identifies exactly one source and cannot be reassigned or duplicated.
CREATE TABLE pas."QuoteAction" (
    "QuoteId" uuid NOT NULL REFERENCES pas."Quotation",
    "Action" text NOT NULL CHECK (btrim("Action") <> ''),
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
    "Action" text,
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
    "Relation" text,
    "Actions" pas.quote_action_result[]
);
