CREATE TABLE pas."CustomerAddress" (
    "CustomerReference" text NOT NULL REFERENCES pas."Customer",
    "Use" text NOT NULL,
    "Source" text NOT NULL,
    "Line1" text NOT NULL,
    "Line2" text,
    "Town" text NOT NULL,
    "County" text,
    "Postcode" text NOT NULL,
    "Country" text NOT NULL,
    "EffectiveFrom" date NOT NULL,
    "EffectiveUntilExclusive" date,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("CustomerReference", "Use", "EffectiveFrom"),
    CHECK ("EffectiveFrom" < "EffectiveUntilExclusive")
);

CREATE UNIQUE INDEX "CustomerAddressOpen" ON pas."CustomerAddress" ("CustomerReference", "Use")
    WHERE "EffectiveUntilExclusive" IS NULL;

CREATE TABLE pas."CustomerAddress_A" (
    LIKE pas."CustomerAddress",
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("CustomerReference", "Use", "EffectiveFrom", "ReplacedBy")
);
