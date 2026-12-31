CREATE TABLE pas."CustomerMerge" (
    "Id" bigint PRIMARY KEY REFERENCES pas."Event",
    "Survivor" text NOT NULL,
    "Duplicate" text NOT NULL,
    "SurvivorRevision" bigint NOT NULL REFERENCES pas."Event",
    "DuplicateRevision" bigint NOT NULL REFERENCES pas."Event",
    "SelectedFields" text[] NOT NULL,
    "DuplicateFields" text[] NOT NULL,
    "Maker" text NOT NULL,
    "MakerName" text NOT NULL,
    "Revision" bigint NOT NULL REFERENCES pas."Event",
    "Status" text NOT NULL,
    "Checker" text,
    "Reason" text,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    CHECK ("Survivor" <> "Duplicate"),
    CHECK ("DuplicateFields" <@ "SelectedFields")
);

CREATE TABLE pas."CustomerMerge_A" (
    LIKE pas."CustomerMerge" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Id", "ReplacedBy"),
    FOREIGN KEY ("Revision") REFERENCES pas."Event"
);

CREATE TABLE pas."CustomerAlias" (
    "Reference" text PRIMARY KEY,
    "Survivor" text NOT NULL REFERENCES pas."Customer",
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    CHECK ("Reference" <> "Survivor")
);

CREATE INDEX "CustomerAliasSurvivor" ON pas."CustomerAlias" ("Survivor");

CREATE TABLE pas."CustomerAlias_A" (
    LIKE pas."CustomerAlias" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Reference", "ReplacedBy"),
    FOREIGN KEY ("EventID") REFERENCES pas."Event"
);
