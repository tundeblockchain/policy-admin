/*
 * Description: Archive both customer rows, patch retained fields and record before/after values.
 *              e and actor identify the event and username. keep_ref and old_ref are the
 *              original references. fields lists the source columns selected by the service.
 * Amendments:
 *   PAS-30  Typed personal, employment and contact selections.
 */
CREATE PROCEDURE pas."CustomerMergeDetails_u"(
    IN e bigint,
    IN actor text,
    IN keep_ref text,
    IN old_ref text,
    IN fields text[]
)
LANGUAGE plpgsql SET search_path = pg_catalog
AS $$
DECLARE
    prior pas."Customer";
    other pas."Customer";
    saved pas."Customer";
BEGIN
    SELECT * INTO STRICT prior FROM pas."Customer" WHERE "Reference" = keep_ref FOR UPDATE;
    SELECT * INTO STRICT other FROM pas."Customer" WHERE "Reference" = old_ref FOR UPDATE;
    INSERT INTO pas."Customer_A" SELECT prior.*, e;
    INSERT INTO pas."Customer_A" SELECT other.*, e;

    UPDATE pas."Customer" SET
        "Title" = CASE WHEN 'personal.title' = ANY(fields)
            THEN other."Title" ELSE prior."Title" END,
        "GivenNames" = CASE WHEN 'personal.givenNames' = ANY(fields)
            THEN other."GivenNames" ELSE prior."GivenNames" END,
        "Surname" = CASE WHEN 'personal.surname' = ANY(fields)
            THEN other."Surname" ELSE prior."Surname" END,
        "DateOfBirth" = CASE WHEN 'personal.dateOfBirth' = ANY(fields)
            THEN other."DateOfBirth" ELSE prior."DateOfBirth" END,
        "Nationality" = CASE WHEN 'personal.nationality' = ANY(fields)
            THEN other."Nationality" ELSE prior."Nationality" END,
        "CountryOfBirth" = CASE WHEN 'personal.countryOfBirth' = ANY(fields)
            THEN other."CountryOfBirth" ELSE prior."CountryOfBirth" END,
        "CountryOfResidence" = CASE WHEN 'personal.countryOfResidence' = ANY(fields)
            THEN other."CountryOfResidence" ELSE prior."CountryOfResidence" END,
        "Occupation" = CASE WHEN 'employment.occupation' = ANY(fields)
            THEN other."Occupation" ELSE prior."Occupation" END,
        "Status" = CASE WHEN 'employment.status' = ANY(fields)
            THEN other."Status" ELSE prior."Status" END,
        "Employer" = CASE WHEN 'employment.employer' = ANY(fields)
            THEN other."Employer" ELSE prior."Employer" END,
        "Email" = CASE WHEN 'contact.email' = ANY(fields)
            THEN other."Email" ELSE prior."Email" END,
        "Mobile" = CASE WHEN 'contact.mobile' = ANY(fields)
            THEN other."Mobile" ELSE prior."Mobile" END,
        "Telephone" = CASE WHEN 'contact.telephone' = ANY(fields)
            THEN other."Telephone" ELSE prior."Telephone" END,
        "PreferredMethod" = CASE WHEN 'contact.preferredMethod' = ANY(fields)
            THEN other."PreferredMethod" ELSE prior."PreferredMethod" END,
        "MarketingEmail" = CASE WHEN 'contact.marketingEmail' = ANY(fields)
            THEN other."MarketingEmail" ELSE prior."MarketingEmail" END,
        "MarketingSms" = CASE WHEN 'contact.marketingSms' = ANY(fields)
            THEN other."MarketingSms" ELSE prior."MarketingSms" END,
        "MarketingPhone" = CASE WHEN 'contact.marketingPhone' = ANY(fields)
            THEN other."MarketingPhone" ELSE prior."MarketingPhone" END,
        "MarketingPost" = CASE WHEN 'contact.marketingPost' = ANY(fields)
            THEN other."MarketingPost" ELSE prior."MarketingPost" END,
        "EventID" = e, "ChangedBy" = actor, "DateModified" = transaction_timestamp()
     WHERE "Reference" = keep_ref
     RETURNING * INTO STRICT saved;

    CALL pas."Audit_i"(e, keep_ref, 'Title', prior."Title"::text, saved."Title"::text);
    CALL pas."Audit_i"(e, keep_ref, 'GivenNames', prior."GivenNames"::text, saved."GivenNames"::text);
    CALL pas."Audit_i"(e, keep_ref, 'Surname', prior."Surname"::text, saved."Surname"::text);
    CALL pas."Audit_i"(e, keep_ref, 'DateOfBirth', prior."DateOfBirth"::text, saved."DateOfBirth"::text);
    CALL pas."Audit_i"(e, keep_ref, 'Nationality', prior."Nationality"::text, saved."Nationality"::text);
    CALL pas."Audit_i"(e, keep_ref, 'CountryOfBirth', prior."CountryOfBirth"::text, saved."CountryOfBirth"::text);
    CALL pas."Audit_i"(e, keep_ref, 'CountryOfResidence', prior."CountryOfResidence"::text, saved."CountryOfResidence"::text);
    CALL pas."Audit_i"(e, keep_ref, 'Occupation', prior."Occupation"::text, saved."Occupation"::text);
    CALL pas."Audit_i"(e, keep_ref, 'Status', prior."Status"::text, saved."Status"::text);
    CALL pas."Audit_i"(e, keep_ref, 'Employer', prior."Employer"::text, saved."Employer"::text);
    CALL pas."Audit_i"(e, keep_ref, 'Email', prior."Email"::text, saved."Email"::text);
    CALL pas."Audit_i"(e, keep_ref, 'Mobile', prior."Mobile"::text, saved."Mobile"::text);
    CALL pas."Audit_i"(e, keep_ref, 'Telephone', prior."Telephone"::text, saved."Telephone"::text);
    CALL pas."Audit_i"(e, keep_ref, 'PreferredMethod', prior."PreferredMethod"::text, saved."PreferredMethod"::text);
    CALL pas."Audit_i"(e, keep_ref, 'MarketingEmail', prior."MarketingEmail"::text, saved."MarketingEmail"::text);
    CALL pas."Audit_i"(e, keep_ref, 'MarketingSms', prior."MarketingSms"::text, saved."MarketingSms"::text);
    CALL pas."Audit_i"(e, keep_ref, 'MarketingPhone', prior."MarketingPhone"::text, saved."MarketingPhone"::text);
    CALL pas."Audit_i"(e, keep_ref, 'MarketingPost', prior."MarketingPost"::text, saved."MarketingPost"::text);
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."CustomerMergeDetails_u" FROM PUBLIC;
