CREATE TYPE pas.matchcandidate_result AS (
    "Reference" text,
    "GivenNames" text,
    "Surname" text,
    "Postcode" text
);

CREATE TYPE pas.mergerow_result AS (
    "Id" bigint,
    "Survivor" text,
    "Duplicate" text,
    "SurvivorRevision" bigint,
    "DuplicateRevision" bigint,
    "SelectedFields" text[],
    "DuplicateFields" text[],
    "Maker" text,
    "MakerName" text,
    "Revision" bigint,
    "Status" text
);

CREATE TYPE pas.mergecustomer_result AS (
    "Reference" text,
    "Revision" bigint,
    "BrokerageId" text,
    "AssignedSubject" text
);
