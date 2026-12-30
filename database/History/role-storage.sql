-- Expand without modifying event history or granting access to legacy profiles.
ALTER TABLE pas."Profile" ADD COLUMN "Username" text CHECK ("Username" ~ '[^[:space:]]');
ALTER TABLE pas."Profile_A" ADD COLUMN "Username" text;
CREATE UNIQUE INDEX "Profile_Username" ON pas."Profile" (lower("Username"));

CREATE TABLE pas."Role" (
  "Name" text PRIMARY KEY CHECK ("Name" = btrim("Name") AND "Name" ~ '[^[:space:]]'),
  "Permissions" text[] NOT NULL CHECK (array_position("Permissions",NULL) IS NULL),
  "Revision" bigint NOT NULL,
  "EventID" bigint NOT NULL REFERENCES pas."Event",
  "ChangedBy" text NOT NULL,
  "DateModified" timestamptz NOT NULL
);
CREATE UNIQUE INDEX "Role_Name" ON pas."Role" (lower("Name"));
CREATE TABLE pas."Role_A" (
  LIKE pas."Role",
  "ReplacedBy" bigint NOT NULL REFERENCES pas."Event",
  PRIMARY KEY ("Name","EventID"),
  FOREIGN KEY ("EventID") REFERENCES pas."Event"
);
