# Quote history

Apply `quote-history.xml` through the baseline before enabling the new API. The foreign keys can briefly block quotation writers. Existing snapshots stay untouched. A missing revision row indicates a legacy pricing date without a recorded expiry. The service supplies the fallback validity.

Create each new quote and its revision on the same connection in one transaction, without an intervening savepoint. The revision must reference an earlier quote in the same brokerage and assignment when it has a parent. Take the exclusive access lock before loading an existing quote for a change. This serialises competing actions with publication and permission changes. Reads and unrelated new calculations keep the shared lock.

`Quotation_f` returns all revisions in the supplied scope as one typed array. Monitor memory and response time as history grows. The service checks the current actor before supplying the filter and separately controls access to premium breakdowns.

Run `verify-quotation.sql` on a disposable database. Rollback refuses to discard revisions, acceptance or application handoffs. Use forward repair or restore a tested backup if any have been written.
