# Reviewing product configuration

This walkthrough uses fictional data and two separate internal accounts. It covers PAS-33, PAS-35, PAS-37, PAS-64 and PAS-22.

## Publish a formula and check the quotation

1. Use a published product and matching published rate table. For a single band, no threshold is needed. With two bands A and B and an upper limit of £250,000 for A, £250,000 belongs to A and £250,001 to B. Each benefit selects its own band.
2. As a maker with rate management and approval submission access, save a formula and run a premium comparison. The exact formula must have a successful saved scenario on its side of the comparison. A failed joint-life lookup alone does not qualify.
3. On the formula card, enter the effective start and optional exclusive end within the product period. Submit for approval. The checker needs rate change authority and must be independent of the author and maker.
4. Open **Approvals → Formulas** as the checker. Check the formula reference, dates, factors, loadings, fees, minimums and rounding. Approve and verify the published status.
5. Open **Quotations** with `quotes.calculate`. Use **Quick quote** for anonymous lives or **Full quote** with `customers.fetch` for linked records. Only users with `quotes.breakdown` can inspect the detailed calculation.
6. For the browser test's 1 January 2031 start, use a single non-smoker born 1 January 1996, a 20-year term and £280,000 of life cover. At £1.25 per £1,000 with a £10 annual policy fee and no other adjustments, expect a QUO reference, £360 annually and £30 per month.

If a published version is missing or ambiguous, review the effective periods before retrying. An unconfigured multi-band product needs a new product version with thresholds.

## Review a questionnaire and its rules

1. As a maker with `products.manage`, `approvals.fetch` and `approvals.submit`, open **Questionnaires**. Select a product, a saved questionnaire and a rule version linked to it.
2. Run synthetic cases to check conditional questions and outcomes. A decline takes precedence over referral, then acceptance. No match means referral. The simulations remain separate from publication.
3. Choose **Submit for approval**. Open **View questionnaire approvals** and check the request is pending. The submitter and the authors of either version cannot approve it.
4. Sign in as an independent internal checker with `approvals.fetch` and `approvals.approve`. Open **Approvals → Questionnaires**. Inspect the version references, question order, conditions, exact answers and rule outcomes.
5. Reject with a reason. As the maker, reopen the pair, check the reason and submit again. The rejected attempt remains visible. A referral instead lets the maker resubmit the pending work through the approval queue.
6. As the checker, approve the new request. Reload and verify the exact pair is published together and the rejection remains in history. Later edits create separate versions.

Both accounts must be configured for approvals. This workflow uses product publication authority. It does not assess a live application.

## Prepare a product or rate request

1. The maker needs `approvals.fetch`, `approvals.submit` and the relevant management permission (`products.manage` or `rates.manage`). The checker needs `approvals.fetch` and `approvals.approve`. Both must be configured for approvals.
2. Save a draft in Product versions or Rate imports and submit that version for approval. A generic request cannot publish a version.
3. The checker opens **Approvals → Publications**. Neither the draft creator nor the submitter can review their own change.
4. Check the product limits, benefits and effective period. A rate version can only be published once its product is published for the applicable period.

## Compare rates

Open the rate table on a rate request. An internal reviewer with approval access or a rate manager with queue access can inspect the rows.

- Filter by age, smoking status, term in years, benefit code and cover band. For joint cover, age and smoking status must describe the same person. Either life may match.
- The baseline is the published rate version for the same product version with the latest start before the candidate start. A rate for a different product version cannot supply the baseline.
- Match both lives and their smoking status, term, benefit and band. For example, moving from 1.25 to 1.50 is a 20% increase. A missing match or a previous rate of zero has no defined percentage change.
- Export downloads the entire filtered result, including rows beyond the visible page. If another checker publishes a newer baseline, refresh and inspect the new comparison before downloading. Use the [import template](../../backend/RateImports.md) for new drafts.

## Decide

Approve to publish from the configured date. A successor closes the preceding open-ended period at the successor's start. A new product can also close the previous product's open-ended rates. Finite overlaps block approval. Previously issued terms and unchanged valid quotes keep their saved versions.

Reject with a reason or refer for clarification. The maker can withdraw a pending or referred request. They can resubmit a referred version if it still fits the product period. If another user already acted, refresh before deciding. A failed decision must leave the previous published terms intact.

## PAS-33 and PAS-37 acceptance examples

- Submit product and rate versions separately. An independent checker approves the exact version. Approval publishes it in the same transaction, with eligibility determined by its configured dates.
- A successor beginning on 1 July closes the previous open-ended version at the start of 1 July. Rate succession applies within the same product version. Preserve the earlier history, unchanged valid quotes and issued terms.
- A rate version cannot publish against a draft product. A new quote starting on 1 July requires both a published product and its applicable published rates for that date. A product with rates starting on 2 July cannot provide a price for 1 July.
- Rejection, referral and withdrawal leave published terms unchanged. A stale or concurrent decision must never result in a second publication.
