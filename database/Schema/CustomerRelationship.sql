-- Each context is an opaque shared link. A customer may hold multiple roles on one link.
CREATE TABLE pas."CustomerRelationship" (
    "Context" text NOT NULL CHECK (btrim("Context") <> ''),
    "Reference" text NOT NULL REFERENCES pas."Customer",
    "Role" text NOT NULL CHECK (btrim("Role") <> ''),
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL CHECK (btrim("ChangedBy") <> ''),
    "DateModified" timestamptz NOT NULL,
    PRIMARY KEY ("Context", "Reference", "Role")
);

CREATE INDEX "CustomerRelationshipByCustomer" ON pas."CustomerRelationship" ("Reference", "Context");

CREATE TABLE pas."CustomerRelationship_A" (
    LIKE pas."CustomerRelationship" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Context", "Reference", "Role", "ReplacedBy"),
    FOREIGN KEY ("EventID") REFERENCES pas."Event"
);
