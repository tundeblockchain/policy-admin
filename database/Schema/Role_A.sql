-- Native baseline table. Apply with Liquibase through baseline.xml.
CREATE TABLE pas."Role_A" (
    "Name" text NOT NULL,
    "Permissions" text[] NOT NULL,
    "Revision" bigint NOT NULL,
    "EventID" bigint NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamp with time zone NOT NULL,
    "ReplacedBy" bigint NOT NULL
);

ALTER TABLE ONLY pas."Role_A"
    ADD CONSTRAINT "Role_A_pkey" PRIMARY KEY ("Name", "EventID");

ALTER TABLE ONLY pas."Role_A"
    ADD CONSTRAINT "Role_A_EventID_fkey" FOREIGN KEY ("EventID") REFERENCES pas."Event"("EventID");

ALTER TABLE ONLY pas."Role_A"
    ADD CONSTRAINT "Role_A_ReplacedBy_fkey" FOREIGN KEY ("ReplacedBy") REFERENCES pas."Event"("EventID");
