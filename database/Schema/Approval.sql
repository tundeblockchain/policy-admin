CREATE TABLE pas."Approval" (
    "Id"              uuid PRIMARY KEY,
    "Transaction"     text NOT NULL,
    "Description"     text NOT NULL CHECK (length("Description") BETWEEN 1 AND 500),
    "Amount"          numeric CHECK ("Amount" > 0 AND "Amount" = round("Amount", 2)),
    "Status"          text NOT NULL,
    "MakerUid"        text NOT NULL,
    "Maker"           text NOT NULL,
    "CheckerUid"      text,
    "Checker"         text,
    "EventID"         bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy"       text NOT NULL,
    "DateModified"    timestamptz NOT NULL,
    CHECK (("CheckerUid" IS NULL) = ("Checker" IS NULL))
);

CREATE TABLE pas."Approval_A" (
    LIKE pas."Approval" INCLUDING CONSTRAINTS,
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Id", "EventID"),
    FOREIGN KEY ("EventID") REFERENCES pas."Event"
);
