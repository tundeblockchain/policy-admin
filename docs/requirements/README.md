# Product decisions

Policy Admin is a single-tenant, configurable platform for multiple insurance products. It supports insurers, managing general agents (MGAs) and brokers. The first release targets UK life insurance. Internal staff and external brokers will use the platform. Customer self-service is deferred.

## Level Term Assurance

The product owner approved these demonstration defaults. They describe the portfolio project only. Production rates, clinical criteria and insurer terms have not been supplied.

| Setting | Approved default |
| --- | --- |
| Product name | Level Term Assurance |
| Currency | GBP |
| Lives assured | Single or joint life |
| Joint-life death benefit | Pay on first death |
| Entry age | 18 to 65 inclusive |
| Maximum age at expiry | 85 |
| Policy term | 5 to 50 years inclusive |
| Sum assured | Fixed, £10,000 to £5,000,000 inclusive |
| Premiums | Guaranteed, payable monthly or annually |
| Critical illness cover | Optional, accelerated or additional |
| Terminal illness benefit | Included within life cover |

The term and expiry limits both apply. A term within the allowed range can still take a life beyond the maximum expiry age.

## Benefits and joint-life policies

A policy can contain multiple benefits. Administrators can configure the sum assured, premium and eligibility rules separately for each benefit. The MVP includes life cover, optional critical illness cover and a terminal illness benefit within life cover. Phase 2 adds waiver of premium, children's critical illness cover, accidental death benefit and indexation.

An accelerated critical illness payment reduces remaining life cover by the amount paid. An additional critical illness payment leaves life cover unchanged. These examples use a qualifying claim on fictional policies.

| Benefit type | Original life cover | Critical illness payment | Remaining life cover |
| --- | --- | --- | --- |
| Accelerated | £200,000 | £50,000 | £150,000 |
| Additional | £200,000 | £50,000 | £200,000 |

Both joint applicants must meet the eligibility requirements. Each completes a separate medical questionnaire and receives an individual underwriting assessment. Either life assured can trigger a qualifying critical illness claim when the benefit is selected. The first death triggers the remaining life benefit and the policy ends after payment.

| Joint-life example | Expected result |
| --- | --- |
| One applicant meets the age limits and the other is 17 at entry | The joint application fails eligibility. |
| The second applicant has a qualifying illness under the accelerated example above | The payment leaves £150,000 of life cover, just as it would for the first applicant. |
| The first death occurs with £150,000 of life cover remaining | Pay £150,000 and end the policy. No second death payment is due. |

## Administrator capabilities

| ID | Approved capability | Acceptance example using fictional data |
| --- | --- | --- |
| CFG-01 | Create effective-dated product versions. Issued policies retain their original configuration. | A policy issued on 1 June 2030 under version 1 keeps its version 1 terms when version 2 takes effect on 1 July 2030. |
| CFG-02 | Configure application questions and conditional follow-ups. | When a tobacco-use follow-up is configured for a Yes answer, Yes reveals the question and No hides it. |
| CFG-03 | Upload and maintain rate tables by age, smoking status, term and sum assured. | With two test rows differing only by smoking status, changing that answer selects the corresponding row. |
| CFG-04 | Configure rules to accept, decline or refer applications to an underwriter. | With one matching test rule and no competing rules, each of the three configured outcomes produces its corresponding decision. |

## Product limit examples

Use a single life with cover starting on a birthday. Assume the stated age at entry and expiry. Each row tests only the product limits. Passing these checks leaves underwriting outstanding.

| Entry age | Term in years | Expiry age | Sum assured | Expected result |
| --- | --- | --- | --- | --- |
| 18 | 5 | 23 | £10,000 | Pass at the lower limits |
| 35 | 50 | 85 | £5,000,000 | Pass at the maximum term, expiry age and sum assured |
| 65 | 20 | 85 | £100,000 | Pass at maximum entry age |
| 65 | 21 | 86 | £100,000 | Fail the expiry age limit |
| 17 | 10 | 27 | £100,000 | Fail the minimum entry age |
| 66 | 10 | 76 | £100,000 | Fail the maximum entry age |
| 30 | 4 | 34 | £100,000 | Fail the minimum term |
| 30 | 51 | 81 | £100,000 | Fail the maximum term |
| 30 | 10 | 40 | £9,999 | Fail the minimum sum assured |
| 30 | 10 | 40 | £5,000,001 | Fail the maximum sum assured |

## Users, roles and permissions

Administrators can create custom roles and assign granular permissions. Users can hold multiple roles. Broker access remains limited to the user's brokerage. A broker may issue a policy only with issue authority and completed underwriting that permits issue.

| Internal role | Responsibility |
| --- | --- |
| System Administrator | Manage users, roles, permissions and system settings |
| Product Administrator | Maintain products, benefits, rates and business rules |
| New Business Officer | Manage customers, quotes and applications |
| Underwriter | Assess referrals and decide within authority |
| Senior Underwriter | Handle escalations and authorised overrides |
| Policy Administrator | Service, amend and cancel policies |
| Finance Officer | Manage premiums, payments and refunds |
| Claims Assessor | Register and assess claims |
| Compliance Officer | Review audit history and reporting |

| External role | Responsibility within the brokerage |
| --- | --- |
| Broker Administrator | Manage brokerage users and business |
| Broker | Manage customers, quotes and applications |
| Broker Read-Only | View permitted records without editing |

Permissions are configurable by action. Examples include viewing, creating, editing and archiving customers, recalculating and converting quotes, viewing referrals, accepting, declining, applying loadings, overriding decisions, and viewing, issuing, amending, cancelling and reinstating policies.

### Underwriting authority

| Authority level | Configurable demonstration limit |
| --- | --- |
| Junior Underwriter | £250,000 |
| Underwriter | £500,000 |
| Senior Underwriter | £1,000,000 |
| Chief Underwriter | £5,000,000 |

Escalate applications above the decision maker's limit. For an Underwriter with a £500,000 limit, an assessed amount of £500,000 is within authority. £500,001 requires escalation. The calculation of exposure across benefits and lives remains open.

### Maker-checker approval

Configure approval by transaction type for product publication, rate changes, underwriting overrides, large refunds and backdated policy changes. When enabled, a different authorised user must approve the change before it takes effect. Keep a complete audit trail including the change, identities, timestamps and outcome.

| Scenario | Expected result |
| --- | --- |
| A broker searches for a customer held only by a different brokerage | Return no matching record and deny direct access. |
| An authorised broker tries to issue while a referral is pending | Block issuance. |
| A rate editor also holds the approval role and attempts to approve their own change with maker-checker enabled | Block self-approval and retain the pending change for a different authorised reviewer. |

## Customer management

The MVP supports individuals. Corporate entities and trusts follow in Phase 2. Reuse a customer's permanent record across quotes, applications and multiple policies. Store roles on each relationship so one person can be a policyholder, life assured and premium payer on the same policy. Support beneficiaries where applicable, adviser links, spouse and dependant relationships, and trustee links when trusts are introduced.

| Record | Example permanent reference |
| --- | --- |
| Customer | CUS-000001 |
| Quotation | QUO-000001 |
| Application | APP-000001 |
| Policy | POL-000001 |
| Claim | CLM-000001 |

### Customer record and access

- Capture title, given names, surname, date of birth, nationality, country of birth and residency. Record occupation, employment status and employer.
- Support email, mobile and telephone numbers, preferred contact method and marketing preferences.
- Maintain effective-dated residential, correspondence and previous addresses. Offer UK postcode lookup and manual entry.
- Record identity verification and financial crime screening status. Simulate identity verification initially and allow a future provider integration.
- Provide a permission-filtered overview with personal details, contacts, addresses, relationships, quotes, applications, policies, payments, claims, documents, attachments, notes, correspondence and audit history. Secure medical disclosures and underwriting information separately in application and underwriting records.
- Check for duplicates during creation using configurable criteria. Show potential matches only within the user's authorised scope. Restrict merges to authorised users and require approval.
- Audit changes with previous and new values. For authorised deletion, archive the current row before removing it. Apply configurable retention to archived data. See [record history](../architecture/database.md).

### Acceptance examples

| Scenario | Expected result |
| --- | --- |
| Two joint policyholders are both insured and only one pays premiums | Link two customer records to the policy. Assign the payer role only to the paying customer. |
| Name, date of birth and postcode match an accessible record under the configured criteria | Offer the existing record before creating another. Do not merge automatically. |
| The only duplicate belongs to another brokerage | Do not reveal the record or its existence to the broker. |
| A postcode lookup fails and the customer has moved | Allow manual entry and preserve the earlier address with its effective dates. |
| A user can view a customer's policies but lacks underwriting access | Show permitted policy details without exposing medical answers or underwriting notes. |

## Quotation and rating

Quick quotes provide indicative premiums without customer registration. Full quotes link to customer records. Only an accepted, valid full quote can convert to an application.

1. Select a product and single or joint cover. Capture each life's date of birth and smoking status. Calculate age at last birthday on the proposed commencement date.
2. Select benefits, critical illness type where applicable, sums assured, term, commencement date and premium frequency. Validate eligibility before pricing.
3. Display the premium, save revisions, duplicate quotes, compare up to four scenarios side by side and generate PDF illustrations.
4. Track Draft, Calculated, Presented, Accepted and Converted to Application. Also support Expired, Declined, Withdrawn and Superseded.

Validity is configurable and defaults to 30 days. Hold quoted base rates during validity for unchanged inputs, subject to underwriting. Recalculate expired quotes at current applicable rates. Preserve each saved revision, its inputs, rate versions and calculation breakdown. Restrict breakdown access to authorised users.

### Rating configuration

Product administrators can create and maintain independently versioned, effective-dated rate tables, import CSV and Excel files, configure factors and build formulas without code using a controlled formula builder. The simulator compares proposed and current premiums across batches of fictional scenarios before approval and publication. Retain historical versions.

- MVP factors include age, smoking status, term, sum assured band, benefit type, single or joint cover, premium frequency and medical and occupational loadings. Joint rating is configurable, initially using dedicated joint-life tables.
- Base premium per benefit = sum assured / 1,000 × applicable annual rate. Total premium = sum of benefit premiums + underwriting loadings + policy fees − discounts. Support configurable minimum premiums and fees. Configure broker commission separately.
- Support monthly and annual payments. Round premiums to two decimal places using configurable rounding rules. Promotional discounts and distribution channel adjustments follow in Phase 2.
- If any required rate is missing, block the calculation and flag the configuration issue.

### Fictional acceptance examples

| Scenario | Expected result |
| --- | --- |
| Non-smoker born 15 June 1990, cover starts 1 April 2027, 25-year term, £250,000 life cover at £0.92 per £1,000 plus £120 annual accelerated critical illness premium for £50,000 cover | Age 36. Life premium £230.00. With no other adjustments, annual total £350.00 and illustrated monthly premium £29.17. |
| New rates take effect during a valid full quote with unchanged inputs | Preserve the quoted base rates and retain any underwriting adjustments separately. |
| A joint-life rate is missing but single-life rates exist | Flag the missing rate and return no premium. |
| A quick quote is selected for application | Require a linked, accepted full quote before conversion. |

## Applications and underwriting

Create a resumable draft from an accepted, valid full quote. Carry forward customer and quotation details. Capture financial and occupational information, electronic declarations and consent. Preserve every submission as a snapshot. Amended disclosures create a new version for reassessment without overwriting the original.

### Questionnaires and evidence

Each life assured completes a separate questionnaire covering personal details, medical and family history, lifestyle, occupation, travel, financial circumstances and declarations. Administrators configure required fields, validation, dependencies, order and conditional follow-ups. Support yes/no, single and multiple selection, free text, numeric, currency, date, repeatable groups and attachments.

Restrict broker access to medical information. Underwriters can manually request medical reports, examination results, financial evidence, identity documents, occupational questionnaires and declarations. Configure evidence categories and track each request's status, due date, reminders, attachments and history. External evidence providers are deferred.

### Decisions and workbench

Use fictional rules for demonstrations. Version underwriting rules independently, simulate changes before publication and retain the rule versions and results used for each assessment. Eligible standard cases may proceed directly to offer. Automatic decline is configurable with manual review by default. Require decision reasons, enforce financial authority limits and require approval for overrides.

Support standard acceptance, rated acceptance, acceptance with exclusions, referral, evidence requests, postponement and decline. Allow partial benefit acceptance and benefit-specific exclusions. Record percentage loadings, fixed amounts, annual amounts per £1,000 of cover or exclusions against the benefit or life, with reasons and effective dates. Recalculate affected premiums and present revised terms for acceptance.

Provide queues for unassigned work, assigned cases, outstanding evidence, senior approvals, overdue work and completed decisions. Each case includes an overview, lives assured, disclosures, evidence, rule results, rating, decisions, restricted notes and audit history.

### Joint-life acceptance examples

Assess both lives independently. The outcomes below apply whichever applicant is assessed first.

| One life | Other life | Combined outcome |
| --- | --- | --- |
| Standard | Standard | Standard offer |
| Standard | Rated | Revised premium offer |
| Rated | Rated | Combined revised premium offer |
| Standard | Referred | Wait for underwriting |
| Standard | Declined | Decline the joint application. The broker may start a separate single-life quote for the remaining applicant. |
| Standard | Postponed | Postpone the joint application |

### Application tracking

Application validity defaults to 90 days and offer validity to 30 days. Both are configurable. Track Draft, Submitted, Underwriting, Awaiting Evidence, Referred, Awaiting Approval, Offered, Accepted, Declined, Postponed, Withdrawn, Expired and Issued. Offer acceptance precedes policy issue. A standard automated decision alone cannot issue a policy.

## Policy lifecycle and servicing

Before issue, check underwriting, acceptance of a valid offer, declarations, evidence, outstanding conditions, payment arrangements and issuing authority. Assign a policy number, establish dates and benefits, create the premium schedule, record commission arrangements and generate documents, communications and an audit entry. Future starts remain Pending Inception until commencement.

Track Active, In Arrears, Lapsed, Cancelled, Expired and Terminated. Track payments, claims and pending changes separately. A pending critical illness claim alone does not end cover. Level term assurance expires without automatic renewal.

### Changes and history

Configure permitted transactions by product. Support contact and name changes, changes to payer, bank details, payment frequency, beneficiaries and servicing broker, cover and term changes, benefit additions and removals, and authorised corrections.

Validate eligibility, preview the premium impact, then obtain any required underwriting, approval and customer acceptance. Detect conflicts between pending amendments before applying them. Require approval for backdating. On the effective date, update affected records, revise payment schedules and generate revised contractual documents.

Use [business events, row archives and field audits](../architecture/database.md) for historical enquiries. Keep effective and processing dates distinct. Reverse a transaction through a linked compensating event that preserves the original history.

### Scheduled servicing

Run daily activation, arrears detection, reminders, lapse, expiry, scheduled amendments and cancellations, anniversary notifications and outstanding task checks. Record executions and failures. Retrying a job must not duplicate a transaction.

Configure cancellation, refunds, lapse and reinstatement by product. Demonstration defaults are 30 days for cooling off, 30 days for the payment grace period and 90 days after lapse for reinstatement. Require a cancellation reason, support future cancellation and require approval for backdating. Reinstatement requires arrears settlement and any configured underwriting.

The permission-filtered policy workspace shows parties, cover, premiums, transactions, historical states, payments, underwriting, claims, commission, documents, correspondence, notes and audit history.

| Scenario | Expected result |
| --- | --- |
| An approved increase from £250,000 to £350,000 is processed on 25 May 2028, effective 1 June 2028 | A historical enquiry shows £250,000 on 31 May and £350,000 on 1 June. |
| Two pending amendments set different sums assured on the same date | Flag the conflict before either change can silently overwrite the other. |
| The expiry job retries after a completed expiry | Keep one expiry event and generate no renewal. |

## Financial management — collections and refunds

The premium payer's customer account holds payment arrangements. A customer can register multiple bank accounts and Direct Debit mandates. Each policy can use a different mandate. The payer may differ from the policyholder.

By default, group instalments for the same payer account, mandate and collection date into one Direct Debit. Preserve each policy's amount within the collection. A shared bank account alone does not qualify instalments for consolidation.

Record received funds on the payer's customer account before allocating them to policy accounts. A collection request alone does not settle an instalment. If collection fails before receipt, leave the affected instalments unpaid and assess arrears per policy.

Route refunds from the policy account back to the original paying customer's account, even after a payer change, unless an authorised exception applies. Customer-to-customer transfers are out of scope for the MVP.

| Acceptance example | Expected result |
| --- | --- |
| One payer owes £30 and £45 on 1 June under mandate A | Request £75 once. On receipt credit the customer account £75, then transfer £30 and £45 to the respective policy accounts. No funds from this receipt remain unallocated. |
| The £45 instalment uses mandate B on the same bank account | Request £30 and £45 separately. |
| Both use mandate A but the £45 instalment is due on 2 June | Issue separate requests on the two dates. |
| A £15 refund is approved on the first policy and the payer is unchanged | Transfer £15 from the first policy account to the payer's customer account. Leave the second policy account unchanged. |
| A payer requests a transfer of £15 to a spouse's customer account | Reject the transfer without changing either balance. |

### Financial controls and broker accounts

Use a double-entry ledger with balanced, immutable postings. Correct errors through linked reversing transactions. Support financial period closing, CSV bank reconciliation, configurable refund approval thresholds and automated arrears management. Simulate payment processing in the MVP.

Generate a rolling 12-month premium schedule. Reconcile rounding in the final instalment of each annual premium period. For £350.00 payable monthly, collect eleven instalments of £29.17 and one of £29.13.

Keep broker accounts separate from customer and policy accounts. Calculate commission independently of premium allocation. Track amounts earned, payable and paid, clawbacks and statements with configurable rules, payment schedules and reconciliation.

### Failed and returned collections

Trace all transactions affected by the original collection across customer, policy, broker and ledger records. Reverse every affected posting once, including linked commission. Preserve original entries and unrelated payments. Restore each affected instalment's outstanding amount and reassess arrears per policy. If no postings exist, record the failure without creating a financial reversal.

| Acceptance example | Expected result |
| --- | --- |
| A £75 collection allocated £30 and £45 to two policies and generated £3 and £4.50 of broker commission before being returned | Reverse the £75 receipt, both allocations and £7.50 of commission. Restore the £30 and £45 amounts due. The payer's net change from the collection and reversal is zero. |
| The same return notification arrives again | No additional reversal, clawback or arrears balance is created. |
| Commission has already been paid externally | Record the broker account clawback and preserve the original payout. Track recovery separately from the reversal. |

## Documents and communications

### Templates and storage

Administrators maintain effective-dated, versioned templates with a rich-text editor, organisation and broker branding, headers, footers, data placeholders, conditional paragraphs and repeating tables. Preview with fictional data and require maker-checker approval before publication. Generate PDFs in English initially and allow future translations.

Support quote illustrations, application summaries and declarations, evidence requests, underwriting decisions and offers, welcome packs, policy schedules and wording, amendment and termination notices, payment schedules, receipts, arrears and refunds, claims correspondence and broker commission and clawback statements.

Store templates, generated files, uploads and attachments in private S3 storage. Store metadata in PostgreSQL, including a unique reference such as DOC-000001, category, description, confidentiality, uploader, timestamp and business links. Link documents to customers, quotes, applications, policies, underwriting cases, claims, financial transactions and broker organisations. Validate and scan uploads for malware before access. Restrict sensitive files and configure retention. Preserve generated originals and link corrections as replacements.

### Delivery and history

Configure event rules by template, recipient, channel, conditions and timing. Release work for processing only after the business transaction commits. Support manual, scheduled and bulk generation. Use a .NET background worker and PostgreSQL queue with retry, duplicate prevention, failure monitoring and delivery history.

Simulate email through Mailpit, SMS and electronic signatures initially. Provide printable letters and internal notifications. Defer live providers, print fulfilment and secure portal delivery. Track simulated outcomes separately from real delivery.

Keep marketing preferences separate from servicing preferences. Apply suppression before dispatch. On a reported death, suspend routine marketing and inappropriate automated messages to that individual and route relevant servicing and claims correspondence for review.

Provide permission-filtered customer and policy timelines with preview, download, manual generation and resend actions. Audit generation, recipient, template version, delivery attempts, outcomes, suppression and resends.

| Acceptance example | Expected result |
| --- | --- |
| A collection reversal rolls back | No payment failure or commission adjustment message is released for that reversal. |
| A committed return affects a payer, policyholder and broker | Apply the configured rules separately for the payer's failure notice, policyholder's arrears notice and broker's commission adjustment. A worker retry does not duplicate delivery. |
| A death is reported after marketing was queued | Suppress the queued message to that person. Preserve the claims team's ability to review correspondence for the appropriate recipient. |
| A corrected schedule replaces an issued schedule | Both documents remain traceable and the original file is unchanged. |

## Claims management

Configure claim types against product benefits. The MVP covers death, critical illness and terminal illness. Phase 2 adds waiver of premium, children's critical illness and accidental death. Allow multiple claims subject to remaining benefits and multiple benefits per claim.

### Registration and assessment

Assign a reference such as CLM-000001. Record policy, benefits, event date and circumstances, notification date, estimated liability, settlement amount, priority and assessor. Identify the life assured, claimant, notifier, policyholder and payment recipients separately. Brokers may notify claims with restricted visibility. Restrict fraud investigation referrals to authorised staff.

Use business events and row archives to reconstruct cover, exclusions and remaining benefits at the insured event date. Configure evidence by claim type, including death certificates, entitlement documents, identity evidence and medical reports. Track required or optional status, request, due and receipt dates, verification, attachments, reminders and assessor comments.

Provide queues for unassigned, assigned, evidence, assessment, approval, payment, overdue, disputed and reopened cases. The claim workspace includes historical policy details, parties, benefits, previous claims, evidence, assessment, reserves, settlement, correspondence, restricted notes and audit history.

Track Notified, Registered, Awaiting Evidence, Under Assessment, Referred, Awaiting Approval, Approved, Partially Settled, Settled, Declined, Withdrawn, Disputed, Closed and Reopened. Support appeals, additional evidence, reopening and recorded decision reasons.

### Authority and settlement

Claims authority is independent of underwriting authority. Escalate decisions above the configured limit. Every payment requires approval by a different authorised human, including partial payments. Never pay automatically.

| Role | Demonstration settlement authority |
| --- | --- |
| Claims Handler | Registration only |
| Claims Assessor | £100,000 |
| Senior Claims Assessor | £500,000 |
| Claims Manager | £1,000,000 |
| Head of Claims | £5,000,000 |

Use a dedicated account per claim for reserve creation, revisions and releases, approved amounts, outstanding liabilities, payments and reversals. Support partial settlements and multiple verified, authorised recipients. Keep settlements separate from premium and refund balances. Use the immutable double-entry ledger.

### Benefit effects and acceptance examples

Apply benefit changes automatically on settlement. Pending, declined and withdrawn claims do not automatically reduce cover. Death and terminal illness settlements pay the remaining life benefit and terminate the policy. Critical illness pays once per policy, including joint life. Either life may qualify, but both share one entitlement. Apply premium changes according to product rules.

| Scenario | Expected result |
| --- | --- |
| Cover was £350,000 on 15 July, reduced to £200,000 on 1 August and the July event was reported on 10 August | Assess against £350,000 of cover at the event date. |
| A £50,000 critical illness benefit settles on a joint policy with £250,000 life cover | Exhaust critical illness cover for both lives. Leave £200,000 life cover for accelerated cover or £250,000 for additional cover. |
| A £250,000 reserve is revised to £200,000, followed by approved payments of £50,000 and £150,000 | Outstanding reserve falls to £150,000 then zero. Total paid is £200,000. |
| The maker attempts to approve their own £500 payment | Block payment even when the maker's authority exceeds £500. |

### Data model

Use Claim, ClaimType, ClaimParty, ClaimBenefit, ClaimEvidence, ClaimAssessment, ClaimDecision, ClaimAccount, ClaimReserve, ClaimSettlement, ClaimPayment and ClaimNote. Follow the [database conventions](../architecture/database.md) for mutable records.

## Reporting, management information and operational dashboards

### Dashboards and report library

Provide role-based dashboards with configurable widgets, refresh intervals, interactive charts and drill-downs. Apply the same permissions and brokerage boundaries to totals, details and exports. Show when figures were refreshed.

| Audience | Measures and reports |
| --- | --- |
| Executive | New business trends, annualised premiums, conversion, active policies, attrition, claims, arrears, product mix and broker performance |
| New business | Quote and application registers, issued business, conversion, incomplete, declined and withdrawn cases |
| Underwriting | Referrals, straight-through processing, turnaround, evidence, loadings, exclusions, overrides and authority escalations |
| Policy servicing | In-force register, movements, pending amendments, cancellations, lapses, reinstatements, expiries, exposure and persistency |
| Finance | Premiums due and collected, customer and policy balances, aged debt, unallocated funds, failed and returned collections, refunds, commission, clawbacks, trial balance, ledger extracts and bank reconciliation exceptions |
| Claims | Register, benefit mix, reserves, payments, declines, turnaround, claims experience, disputes and reopened cases |
| Broker | Own permitted quotations, applications, policies, commission and clawbacks |
| Compliance | Business overrides, investigation referrals and approval exceptions |
| System administration | Failed jobs, communication failures and service health |

Maintain a metrics dictionary shared by dashboards and reports. Define each measure's source, calculation, date basis, inclusions, exclusions and treatment of reversals. Specify denominators for rates before implementation.

Support current position, effective-date history including later corrections, and the position known at a processing cutoff. Filter by date range and basis, product and version, policy status, brokerage, adviser, assigned user, transaction type, financial period and benefit.

Provide saved filters, CSV, Excel and PDF exports, background generation, execution history and daily, weekly, monthly, quarterly and annual schedules. Use secure download notifications for sensitive reports. Defer custom report building and external BI integration to Phase 2.

### Business audit and deferred access auditing

Authorised investigators can search by business reference, event or transaction ID, actor, time range, event type, table, field and permitted previous or new values. Link Event and Audit entries to archived rows, approvals, underwriting decisions, ledger entries, documents, communications and reversals. Mask sensitive values and restrict details by role.

Defer user activity and access auditing to a later phase. This includes login and logout histories, failed sign-ins, record views, document downloads, user export activity, audit-view access and failed authorisation logs. Exclude ActivityLog, SecurityLog and related dashboard widgets from the MVP. Keep authorisation checks, attribution of business changes, approval history and operational report execution status.

### Operational monitoring

Show background jobs, Direct Debit batches, communication queues, document generation, scheduled reports, database capacity and connections, API errors and latency, backup and restore-test results and integration health. Authorised administrators can retry eligible failures without duplicating transactions.

| Acceptance example | Expected result |
| --- | --- |
| A cancellation is processed on 10 July effective 30 June | A corrected 30 June position includes the cancellation. A report limited to information known on 30 June excludes it. |
| A broker drills into a dashboard count and exports the details | The same permitted population appears in all three views. No other brokerage's records contribute to the total. |
| An investigator opens a returned collection | The originating receipt, allocations, broker commission and reversals are linked. The access itself requires no MVP activity record. |

## Sprint 5 acceptance examples

For product administrators and testers using synthetic Level Term Assurance data:

| Story | Example | Expected result |
| --- | --- | --- |
| PAS-33 | A new quote calculated in June has a proposed start on 1 July when version 2 takes effect. | Use version 2. Preserve unchanged valid quotes and issued terms on their original versions. |
| PAS-33 | A life born on 29 February reaches a birthday in a non-leap year. | Age increases on 28 February. |
| PAS-33 | Critical illness cover exceeds the selected version’s configured maximum. | Reject the amount using that version’s limits. |
| PAS-37 | A rate has nine significant decimal places. | Reject under the default precision of eight. Allow a configurable precision. |
| PAS-37 | An imported rate is zero. | Accept only if explicitly enabled. A missing rate remains missing. |
| PAS-37 | A joint rate appears twice with the lives reversed. | Treat as a duplicate under the default order-independent setting. |
| PAS-37 | A file omits a combination required by the product configuration. | Report the gap against the product-derived grid even when every supplied row is valid. |

## Open decisions

- How should short receipts be allocated across policies and refunds split across multiple original payers?

- When do application and offer validity periods start? Can a valid offer outlast its application? How should combinations of non-standard joint decisions be resolved?

- What happens if an accelerated payment exhausts life cover?
- What triggers the terminal illness benefit? When should partial settlements adjust benefit balances?
- How should a submitted application crossing a version change be handled?
- Which rounding mode and calculation order apply before the final instalment adjustment?
- When does the rate guarantee end for submitted applications? Which underwriting rule takes priority if several match?
- Who operates the installation? Within a brokerage, which records can individual brokers see? Which permissions and approval thresholds are enabled by default?

Link agreed rules to delivery issues and automated tests as the backlog is developed.
