CREATE TABLE pas."PersonalRelationship" (
    "Id" uuid PRIMARY KEY,
    "Reference" text NOT NULL REFERENCES pas."Customer",
    "RelatedReference" text NOT NULL REFERENCES pas."Customer",
    "Type" text NOT NULL CHECK (btrim("Type") <> ''),
    "EffectiveFrom" date NOT NULL,
    "EffectiveUntilExclusive" date,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL CHECK (btrim("ChangedBy") <> ''),
    "DateModified" timestamptz NOT NULL,
    CHECK ("Reference" <> "RelatedReference"),
    CHECK ("EffectiveFrom" < "EffectiveUntilExclusive")
);

CREATE INDEX "PersonalRelationshipSource" ON pas."PersonalRelationship" ("Reference", "EffectiveFrom");
CREATE INDEX "PersonalRelationshipTarget" ON pas."PersonalRelationship" ("RelatedReference", "EffectiveFrom");

CREATE TABLE pas."PersonalRelationship_A" (
    LIKE pas."PersonalRelationship" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Id", "ReplacedBy"),
    FOREIGN KEY ("EventID") REFERENCES pas."Event"
);

CREATE TYPE pas.personalrelationship_result AS (
    "Id" uuid,
    "Reference" text,
    "RelatedReference" text,
    "DisplayName" text,
    "Type" text,
    "EffectiveFrom" date,
    "EffectiveUntilExclusive" date,
    "Revision" bigint
);
