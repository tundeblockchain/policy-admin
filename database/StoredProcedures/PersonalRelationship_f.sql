/*
 * Description: Resolve source_reference, including a retired alias. Apply brokerage_id and
 *              assigned_subject to both customers. Return null current_reference if unavailable,
 *              otherwise the current reference and typed links in stored orientation.
 * Amendments:
 *   PAS-31  Fetch current, historic and scheduled personal relationship periods.
 */
CREATE PROCEDURE pas."PersonalRelationship_f"(
    IN source_reference text,
    IN brokerage_id text,
    IN assigned_subject text,
    OUT current_reference text,
    OUT relationships pas.personalrelationship_result[]
)
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog
AS $$
BEGIN
    SELECT c."Reference" INTO current_reference
      FROM pas."Customer" c
     WHERE c."Reference" = coalesce(
           (SELECT "Survivor" FROM pas."CustomerAlias" WHERE "Reference" = source_reference),
           source_reference)
       AND (brokerage_id IS NULL OR c."BrokerageId" = brokerage_id)
       AND (assigned_subject IS NULL OR c."AssignedSubject" = assigned_subject);

    SELECT ARRAY(
        SELECT ROW(r."Id", r."Reference", r."RelatedReference",
                   c."GivenNames" || ' ' || c."Surname", r."Type", r."EffectiveFrom",
                   r."EffectiveUntilExclusive", r."EventID")::pas.personalrelationship_result
          FROM pas."PersonalRelationship" r
          JOIN pas."Customer" c ON c."Reference" = CASE WHEN r."Reference" = current_reference
                                                       THEN r."RelatedReference" ELSE r."Reference" END
         WHERE (r."Reference" = current_reference OR r."RelatedReference" = current_reference)
           AND (brokerage_id IS NULL OR c."BrokerageId" = brokerage_id)
           AND (assigned_subject IS NULL OR c."AssignedSubject" = assigned_subject)
         ORDER BY r."EffectiveFrom" DESC, r."Id"
    ) INTO relationships;
END
$$;

REVOKE EXECUTE ON PROCEDURE pas."PersonalRelationship_f" FROM PUBLIC;
GRANT EXECUTE ON PROCEDURE pas."PersonalRelationship_f" TO pas_api;
