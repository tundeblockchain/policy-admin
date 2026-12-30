-- Native baseline table. Apply with Liquibase through baseline.xml.
CREATE TABLE pas."Profile_A" (
    "UID" text NOT NULL,
    "DisplayName" text NOT NULL,
    "Roles" text[] NOT NULL,
    "Permissions" text[] NOT NULL,
    "BrokerageID" text,
    "Enabled" boolean NOT NULL,
    "Revision" bigint NOT NULL,
    "EventID" bigint NOT NULL,
    "ReplacedBy" bigint NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamp with time zone NOT NULL,
    "Username" text
);

ALTER TABLE ONLY pas."Profile_A"
    ADD CONSTRAINT "Profile_A_pkey" PRIMARY KEY ("UID", "EventID");

ALTER TABLE ONLY pas."Profile_A"
    ADD CONSTRAINT "Profile_A_EventID_fkey" FOREIGN KEY ("EventID") REFERENCES pas."Event"("EventID");

ALTER TABLE ONLY pas."Profile_A"
    ADD CONSTRAINT "Profile_A_ReplacedBy_fkey" FOREIGN KEY ("ReplacedBy") REFERENCES pas."Event"("EventID");
