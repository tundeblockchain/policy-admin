-- Immutable header for one converted quote. Responses and submission evidence are separate records.
CREATE TABLE pas."ApplicationDraft" (
    "QuoteId" uuid PRIMARY KEY REFERENCES pas."Quotation",
    "ApplicationReference" text NOT NULL UNIQUE REFERENCES pas."QuoteAction" ("ApplicationReference"),
    "QuestionnaireVersionId" uuid NOT NULL REFERENCES pas."QuestionnaireVersion",
    "ExpiresAt" timestamptz NOT NULL,
    "EventID" bigint NOT NULL REFERENCES pas."Event",
    "ChangedBy" text NOT NULL,
    "DateModified" timestamptz NOT NULL
);
