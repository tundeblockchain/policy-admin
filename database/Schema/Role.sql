-- Native baseline table. Apply with Liquibase through baseline.xml.
CREATE TABLE pas."Role" (
    "Name" text NOT NULL,
    "Permissions" text[] NOT NULL,
    "Revision" bigint NOT NULL,
    "EventID" bigint NOT NULL,
    "ChangedBy" text NOT NULL,
    "DateModified" timestamp with time zone NOT NULL,
    CONSTRAINT "Role_Name_check" CHECK ((("Name" = btrim("Name")) AND ("Name" ~ '[^[:space:]]'::text))),
    CONSTRAINT "Role_Permissions_check" CHECK ((array_position("Permissions", NULL::text) IS NULL))
);

ALTER TABLE ONLY pas."Role"
    ADD CONSTRAINT "Role_pkey" PRIMARY KEY ("Name");

CREATE UNIQUE INDEX "Role_Name" ON pas."Role" USING btree (lower("Name"));

ALTER TABLE ONLY pas."Role"
    ADD CONSTRAINT "Role_EventID_fkey" FOREIGN KEY ("EventID") REFERENCES pas."Event"("EventID");
