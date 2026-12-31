CREATE TABLE pas."AuthorityLimit" (
    "Uid" text PRIMARY KEY REFERENCES pas."Profile" ("UID"),
    "Underwriting" numeric NOT NULL CHECK ("Underwriting" >= 0 AND round("Underwriting", 2) = "Underwriting"),
    "Claims" numeric NOT NULL CHECK ("Claims" >= 0 AND round("Claims", 2) = "Claims"),
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL
);

CREATE TABLE pas."AuthorityLimit_A" (
    LIKE pas."AuthorityLimit" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Uid", "EventID"),
    FOREIGN KEY ("EventID") REFERENCES pas."Event"
);
