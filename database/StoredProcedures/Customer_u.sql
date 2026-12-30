/*
 * Description: Insert individual details and record the registration event.
 * Amendments:
 *   PAS-28  Initial typed customer contract.
 */
CREATE PROCEDURE pas."Customer_u"(
    request_id text,
    actor text,
    customer_reference text,
    title text,
    given_names text,
    surname text,
    birth_date date,
    nationality text,
    country_of_birth text,
    country_of_residence text,
    occupation text,
    employment_status text,
    employer text,
    email text,
    mobile text,
    telephone text,
    preferred_method text,
    marketing_email boolean,
    marketing_sms boolean,
    marketing_phone boolean,
    marketing_post boolean,
    identity_status text,
    screening_status text
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog
AS $$
DECLARE
    e bigint;
BEGIN
    INSERT INTO pas."Event" ("RequestID", "Actor", "Operation")
    VALUES (request_id, actor, 'customer.register')
    RETURNING "EventID" INTO e;

    INSERT INTO pas."Customer" (
        "Reference", "Title", "GivenNames", "Surname", "DateOfBirth", "Nationality",
        "CountryOfBirth", "CountryOfResidence", "Occupation", "Status", "Employer",
        "Email", "Mobile", "Telephone", "PreferredMethod",
        "MarketingEmail", "MarketingSms", "MarketingPhone", "MarketingPost",
        "IdentityStatus", "ScreeningStatus", "EventID", "ChangedBy", "DateModified"
    )
    VALUES (
        customer_reference, title, given_names, surname, birth_date, nationality,
        country_of_birth, country_of_residence, occupation, employment_status, employer,
        email, mobile, telephone, preferred_method,
        marketing_email, marketing_sms, marketing_phone, marketing_post,
        identity_status, screening_status, e, actor, transaction_timestamp()
    );

    CALL pas."Audit_i"(e, customer_reference, 'Reference', NULL, customer_reference);
END;
$$;

REVOKE EXECUTE ON PROCEDURE pas."Customer_u" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."Customer_u" TO pas_api;
