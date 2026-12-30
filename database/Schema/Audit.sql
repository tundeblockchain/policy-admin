-- Native baseline table. Apply with Liquibase through baseline.xml.
CREATE TABLE pas."Audit" (
    "EventID" bigint NOT NULL,
    "UID" text NOT NULL,
    "Field" text NOT NULL,
    "Before" text,
    "After" text,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamp with time zone NOT NULL
);

ALTER TABLE ONLY pas."Audit"
    ADD CONSTRAINT "Audit_pkey" PRIMARY KEY ("EventID", "UID", "Field");

ALTER TABLE ONLY pas."Audit"
    ADD CONSTRAINT "Audit_EventID_fkey" FOREIGN KEY ("EventID") REFERENCES pas."Event"("EventID");
