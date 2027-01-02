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

## Sprint extension after acceptance of PAS-29 and PAS-32

### [PAS-34](https://tundetunde000.atlassian.net/browse/PAS-34) — Referrals and evidence

- Given a joint submission with one standard assessment and one referral,
  route only the referred life for review. A decline flagged for manual review
  remains pending. An evidence requirement identifies the affected life without
  inventing a request category or due date.
- Identify work by submission and life. After an amendment, retain the original
  history and prevent action on superseded results. Recheck access on every
  request and keep disclosures and internal notes out of queue summaries.
- Support assignment, evidence categories, requests, reminders, restricted
  attachments and history. External providers remain deferred.

### [PAS-36](https://tundetunde000.atlassian.net/browse/PAS-36) — Combined decisions and offers

- Evaluate the [joint-life examples](../requirements/README.md#joint-life-acceptance-examples)
  in both orders. Require a result for each insured life on the same submission.
  Pending reviews, missing evidence or outstanding approvals prevent an offer.
- A standard result is eligible for standard terms. Rated results require
  revised terms and recalculation. Preserve the quoted base and the separate
  underwriting adjustments. A final decline differs from a rule awaiting review.
- Enforce decision reasons, financial authority and independent approval
  of overrides. Record offer terms, expiry (configurable, default 30 days) and
  explicit acceptance separately from policy issue.

### Agreed decisions for referrals and offers

- Preserve open evidence requests for unchanged lives. Review each open request
  for a changed life before proceeding. A subsequent change requires a fresh review.
- A final decline takes priority over postponement. A proposed decline awaiting
  human review is still pending.
- For a joint benefit, add each percentage against its original base premium.
  Add each fixed or per-£1,000 amount once. For example, a £200 base with 10%
  and 20% loadings, £5 fixed and £0.10 per £1,000 of £100,000 cover adds £75.
- Count each covered benefit once towards authority, regardless of the number of lives.
  Escalate above-limit decisions. Changing a final outcome or proceeding after
  a proposed decline requires independent approval. Ordinary referral and evidence
  decisions can proceed within authority.
- Staff and brokers with the dedicated acceptance permission may record confirmed
  applicant consent within their existing application scope. Acceptance never issues a policy.
- A senior reviewer with approval authority may reassign a claimed case to an
  eligible underwriter. Record a reason and retain previous assignments. Determine
  maker and checker separately for each life, even after reassignment.
- Apply filters across the authorised queue before paging. For example, when
  only the 26th submission has evidence due, it appears on page one of that filter.
- Accept synthetic PDF, PNG and JPEG evidence up to 5 MiB per attachment.
  Restrict evidence files and metadata to authorised internal users. Validate
  the name, declared format and file framing. Download as attachments only.
  These demo checks do not scan files for malware.
- Keep life cover mandatory. Removing optional critical illness cover affects the
  whole policy. Specific exclusions apply to one benefit on one life. Show the
  applicant-facing wording separately from internal decision reasons.
- An authorised underwriter may renew an expired offer while the application is
  valid. Preserve its terms and premium, require a reason and obtain new consent.
