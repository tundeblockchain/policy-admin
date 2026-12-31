# Sprint 4 review guide

Use fictional records in an isolated demo. Do not grant review permissions to a shared role just to run a test.

## PAS-31 • Customer relationships

1. Register two customers with different references. Choose the title and each country independently. Try an unlisted title using Other.
2. Open the child's Customer 360° page. Under Relationships choose Add relationship, find the other customer and select Parent. Enter a start date.
3. Follow the related customer's link. The new relationship should appear as Child. Amend a date and confirm that both views reflect the same change.
4. End the relationship. The end date is the first day the link no longer applies. Confirm the earlier period is retained.
5. Try a self-link and an overlapping relationship of the same type. Neither should save. A viewer who cannot access both records must not see the link.

Policy roles remain separate. A personal relationship alone never assigns a payer or gives someone access to a policy.

## PAS-63 • Central approvals

1. As an authorised administrator, compare two fictional duplicates and select the surviving values. Submit the proposal.
2. As a different internal reviewer with `customers.fetch` and `customers.approve`, open [Approvals → Customer merges](http://127.0.0.1:5173/approvals?queue=merges).
3. Check the proposed choices. Reject with a reason or approve and verify the queue refreshes. Use a disposable pair for approval because the merge changes both records.
4. A reviewer with only customer review access should have no general Requests queue. A reviewer with only general approval access should have no Customer merges queue. The proposer cannot approve their own work.

## Rollout and recovery

Back up before applying migrations. Apply the relationship changeset before starting the matching API and UI. Restart the API so the connection pool reads the added PostgreSQL types. Use forward repair or a tested restore after saving links. Do not remove history to force a rollback.
