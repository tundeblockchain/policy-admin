-- Native baseline table. Apply with Liquibase through baseline.xml.
CREATE TABLE pas."Event" (
    "EventID" bigint NOT NULL,
    "RequestID" text NOT NULL,
    "Actor" text NOT NULL,
    "Operation" text NOT NULL,
    "ProcessedAt" timestamp with time zone DEFAULT transaction_timestamp() NOT NULL,
    "ChangedBy" text GENERATED ALWAYS AS ("Actor") STORED NOT NULL,
    "DateModified" timestamp with time zone GENERATED ALWAYS AS ("ProcessedAt") STORED NOT NULL,
    CONSTRAINT "NonBlankActor" CHECK (("Actor" ~ '[^[:space:]]'::text))
);

ALTER TABLE pas."Event" ALTER COLUMN "EventID" ADD GENERATED ALWAYS AS IDENTITY (
    SEQUENCE NAME pas."Event_EventID_seq"
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);

ALTER TABLE ONLY pas."Event"
    ADD CONSTRAINT "Event_RequestID_key" UNIQUE ("RequestID");

ALTER TABLE ONLY pas."Event"
    ADD CONSTRAINT "Event_pkey" PRIMARY KEY ("EventID");
