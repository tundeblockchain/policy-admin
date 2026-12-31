CREATE TYPE pas.manageduser_result AS (
    "Uid" text,
    "Username" text,
    "DisplayName" text,
    "Roles" text[],
    "BrokerageId" text,
    "Active" boolean,
    "Revision" bigint
);

CREATE TYPE pas.managedrole_result AS (
    "Name" text,
    "Permissions" text[],
    "Revision" bigint
);

CREATE TYPE pas.approvalrow_result AS (
    "Id" uuid,
    "Transaction" text,
    "Description" text,
    "Amount" numeric,
    "Status" text,
    "MakerUid" text,
    "Maker" text,
    "Checker" text,
    "Revision" bigint,
    "Reason" text,
    "ChangedBy" text,
    "DateModified" timestamptz
);

CREATE TYPE pas.authoritylimit_result AS (
    "Uid" text,
    "Underwriting" numeric,
    "Claims" numeric,
    "Revision" bigint
);

CREATE TYPE pas.customersummary_result AS (
    "Reference" text,
    "GivenNames" text,
    "Surname" text
);

CREATE TYPE pas.customerrow_result AS (
    "Reference" text,
    "Title" text,
    "GivenNames" text,
    "Surname" text,
    "BirthDate" timestamp,
    "Nationality" text,
    "CountryOfBirth" text,
    "CountryOfResidence" text,
    "Occupation" text,
    "Status" text,
    "Employer" text,
    "Email" text,
    "Mobile" text,
    "Telephone" text,
    "PreferredMethod" text,
    "MarketingEmail" boolean,
    "MarketingSms" boolean,
    "MarketingPhone" boolean,
    "MarketingPost" boolean,
    "IdentityStatus" text,
    "ScreeningStatus" text
);

CREATE TYPE pas.addressrow_result AS (
    "CustomerReference" text,
    "Use" text,
    "Source" text,
    "Line1" text,
    "Line2" text,
    "Town" text,
    "County" text,
    "Postcode" text,
    "Country" text,
    "Starts" timestamp,
    "Ends" timestamp
);

CREATE TYPE pas.customerrelationship_result AS (
    "Reference" text,
    "DisplayName" text,
    "Roles" text[]
);
