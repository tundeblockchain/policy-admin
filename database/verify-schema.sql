\set ON_ERROR_STOP on
BEGIN;
SET LOCAL plpgsql.check_asserts = on;
DO $$ BEGIN
  ASSERT NOT EXISTS (
    SELECT FROM pg_proc p, unnest(p.proallargtypes) t
    WHERE p.pronamespace='pas'::regnamespace AND p.prokind='p'
      AND t NOT IN ('uuid'::regtype,'numeric'::regtype,'text'::regtype,'text[]'::regtype,'bigint'::regtype,'boolean'::regtype,'date'::regtype,'refcursor'::regtype,
          'pas.quote_input'::regtype, 'pas.cover_band_result[]'::regtype,
          'pas.stored_quote_result[]'::regtype, 'timestamptz'::regtype,
          'pas.application_life[]'::regtype, 'pas.application_revision[]'::regtype,
          'pas.underwriting_action'::regtype, 'pas.underwriting_action[]'::regtype, 'bytea'::regtype,
          'pas.product_version_result'::regtype, 'pas.product_version_result[]'::regtype,
          'pas.publication_result[]'::regtype, 'pas.publication_rate_result[]'::regtype, 'integer'::regtype,
          'pas.questionnaire_field[]'::regtype, 'pas.questionnaire_version_result[]'::regtype,
          'pas.questionnaire_publication_result[]'::regtype,
          'pas.formula_publication_result[]'::regtype,
          'pas.underwriting_rule[]'::regtype, 'pas.rule_version_result[]'::regtype,
          'pas.simulation_answer[]'::regtype, 'pas.rule_simulation_result[]'::regtype,
          'pas.formula_version_result[]'::regtype, 'pas.formula_benefit[]'::regtype,
          'pas.simulation_rate_key[]'::regtype, 'pas.simulation_rate_result[]'::regtype,
          'pas.simulation_batch_result[]'::regtype, 'pas.simulation_scenario[]'::regtype,
          'pas.simulation_cover[]'::regtype, 'pas.simulation_result[]'::regtype, 'pas.simulation_benefit[]'::regtype,
          'pas.manageduser_result[]'::regtype, 'pas.managedrole_result[]'::regtype, 'pas.approvalrow_result[]'::regtype,
          'pas.authoritylimit_result[]'::regtype, 'pas.customersummary_result[]'::regtype, 'pas.customerrow_result[]'::regtype,
          'pas.addressrow_result[]'::regtype, 'pas.customerrelationship_result[]'::regtype, 'pas.matchcandidate_result[]'::regtype,
          'pas.mergerow_result[]'::regtype, 'pas.mergecustomer_result[]'::regtype, 'pas.personalrelationship_result[]'::regtype)
      AND t NOT IN ('uuid[]'::regtype, 'numeric[]'::regtype, 'boolean[]'::regtype, 'date[]'::regtype, 'integer[]'::regtype, 'bigint[]'::regtype)
  );
  ASSERT NOT EXISTS (SELECT FROM information_schema.columns WHERE table_schema='pas'
    GROUP BY table_name HAVING NOT (
      array_agg(column_name::text) FILTER (WHERE is_nullable='NO') @> ARRAY['ChangedBy','DateModified']
    ) IS TRUE);
END $$;
ROLLBACK;
