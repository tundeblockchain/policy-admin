-- Native baseline table. Apply with Liquibase through baseline.xml.
CREATE TABLE pas."Profile" (
    "UID" text NOT NULL,
    "DisplayName" text NOT NULL,
    "Roles" text[] NOT NULL,
    "Permissions" text[] NOT NULL,
    "BrokerageID" text,
    "Enabled" boolean NOT NULL,
    "Revision" bigint NOT NULL,
    "EventID" bigint NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamp with time zone NOT NULL,
    "Username" text,
    CONSTRAINT "Profile_Username_check" CHECK (("Username" ~ '[^[:space:]]'::text))
);

ALTER TABLE ONLY pas."Profile"
    ADD CONSTRAINT "Profile_pkey" PRIMARY KEY ("UID");

CREATE UNIQUE INDEX "Profile_Username" ON pas."Profile" USING btree (lower("Username"));

ALTER TABLE ONLY pas."Profile"
    ADD CONSTRAINT "Profile_EventID_fkey" FOREIGN KEY ("EventID") REFERENCES pas."Event"("EventID");
