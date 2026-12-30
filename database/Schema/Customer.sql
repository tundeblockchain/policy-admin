CREATE SEQUENCE pas."CustomerNumber";
CREATE TABLE pas."Customer" (
    "Reference" text PRIMARY KEY,
    "Title" text NOT NULL,
    "GivenNames" text NOT NULL,
    "Surname" text NOT NULL,
    "DateOfBirth" date NOT NULL,
    "Nationality" text NOT NULL,
    "CountryOfBirth" text NOT NULL,
    "CountryOfResidence" text NOT NULL,
    "Occupation" text,
    "Status" text NOT NULL,
    "Employer" text,
    "Email" text,
    "Mobile" text,
    "Telephone" text,
    "PreferredMethod" text,
    "MarketingEmail" boolean,
    "MarketingSms" boolean,
    "MarketingPhone" boolean,
    "MarketingPost" boolean,
    "IdentityStatus" text NOT NULL,
    "ScreeningStatus" text NOT NULL,
    "BrokerageId" text,
    "AssignedSubject" text,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL,
    CHECK ("AssignedSubject" IS NULL OR "BrokerageId" IS NOT NULL)
);

CREATE INDEX "CustomerAssignment" ON pas."Customer" ("BrokerageId", "AssignedSubject");
CREATE TABLE pas."Customer_A" (
    LIKE pas."Customer",
    "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
    PRIMARY KEY ("Reference", "ReplacedBy")
);
