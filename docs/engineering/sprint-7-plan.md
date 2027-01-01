# PAS Sprint 7 — Applications and underwriting

1–15 January 2027 · [M6](https://tundetunde000.atlassian.net/browse/PAS-8)

Demonstrate a converted quote becoming a resumable application. Submit separate
disclosures for each life and explain which fictional rules produced each result.

## First delivery pass

1. [PAS-29](https://tundetunde000.atlassian.net/browse/PAS-29) begins at the
   existing QuoteAction application reference. Open the same draft on repeated
   or simultaneous requests, including references created before Sprint 7.
   Retain the accepted quote revision, linked lives and price. Recheck access
   to both lives on every read and change.
2. Resolve the published questionnaire for the quoted product. The local 18–65
   successor needs its own published questionnaire and rule pair. Use fictional
   scenarios. Never silently substitute another product's questions.
3. Reuse QuestionVisibility for conditional questions. Save each life's progress
   separately. Require visible mandatory answers, declarations and consent at
   submission. Preserve each submission and link amendments to their predecessor.
4. [PAS-32](https://tundetunde000.atlassian.net/browse/PAS-32) can start in
   parallel with synthetic per-life submission fixtures. Reuse the existing
   simulator and retain historical Accept, Refer and Decline results. Record
   version IDs, matched rules, reasons and outcomes against each submitted life.
   Keep the rule result distinct from a human decision. A decline goes to
   manual review by default.

## Acceptance review

- Open the application from Quote 360 twice. Verify one reference, one draft
  and unchanged quoted terms. Another brokerage cannot retrieve the draft.
- Answer a conditional question for the first life, save, reload and switch
  lives. Verify answers do not transfer. Block incomplete consent on submit.
- Amend one disclosure and resubmit. Reproduce both submission snapshots and
  their assessments after a later rule publication.
- Exercise standard, rated, excluded, evidence required, referred, postponed
  and declined cases. Check that restricted information stays out of broker
  responses. Verify no assessment issues a policy.
- Test fresh and existing conversions, concurrent saves and rollback on a
  disposable database. Review API authorisation independently and run browser
  journeys for single and joint applications before handoff.

## Agreed decisions

- Pin the questionnaire on draft creation. Pin the latest compatible published
  rules on each submission, including amendments. Retain previous assessments.
- Allow broker disclosure entry within scope. Restrict medical history and
  internal underwriting notes. Do not expose answers through draft summaries.
- Preserve every match. Decline takes priority, followed by referral. Refer
  conflicting outcomes for manual review. No match also requires referral.
- Default application validity to 90 days and keep the duration configurable.

## Initial implementation choices for review

- Use the first successful draft opening as the start of validity. Reopening a
  draft preserves its expiry. Require application management permission and
  access to the full quote and both customers.
- If no questionnaire or multiple distinct questionnaires are published for
  the same product, return a configuration conflict instead of guessing.
- Treat every answer as sensitive. Only internal staff with medical.fetch may
  read saved answers. Brokers can replace one whole life’s answers without
  seeing the saved values. Reconfirm consent and declarations for that life only.

PAS-34 owns evidence collection and referral queues. PAS-36 owns combined
decisions and offers. Both remain outside this sprint.
